using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Files.Entities;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Gate.Services;

/// <summary>
/// The resident's side of the gate. Access is by residence, not by role: a user may act only for flats they live in
/// (approved Community registration and an active unit assignment).
/// </summary>
public sealed class ResidentGateService(ResidentDbContext db, GateSupport support, GateDeskService desk)
{
    private const string NotYourFlat = "Flat not found, or you do not live there.";
    public static readonly TimeSpan MaxPassLength = TimeSpan.FromDays(31);

    public Task<List<GateUnitDto>> MyUnitsAsync(Guid user, CancellationToken ct) => support.MyUnitsAsync(user, ct);

    private async Task<GateUnitDto?> MyUnitAsync(Guid user, Guid? unitId, CancellationToken ct) =>
        unitId is null ? null : (await support.MyUnitsAsync(user, ct)).SingleOrDefault(x => x.UnitId == unitId);

    // ---------- Visitors ----------

    public async Task<PagedResult<GateVisitDto>> VisitsAsync(Guid user, bool pendingOnly, int page, int pageSize, CancellationToken ct)
    {
        var units = await support.MyUnitsAsync(user, ct);
        var ids = units.Select(x => x.UnitId).ToArray();
        var now = support.Now;
        var q = db.GateVisits.AsNoTracking().Where(x => ids.Contains(x.UnitId));
        if (pendingOnly)
        {
            var cutoff = now - GateSupport.ApprovalTimeout;
            q = q.Where(x => (x.Status == VisitStatuses.PendingApproval && x.RequestedAt > cutoff) || x.Status == VisitStatuses.AtGate);
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.RequestedAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        var labels = units.ToDictionary(x => x.UnitId, x => x.Label);
        return new()
        {
            Items = rows.Select(x => support.MapVisit(x, labels.GetValueOrDefault(x.UnitId, "?"), now, showCollectionCode: true))
                .ToArray(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<GateResult<GateVisitDto>> DecideAsync(Guid user, Guid visitId, bool approve, string? reason, CancellationToken ct)
    {
        var visit = await db.GateVisits.SingleOrDefaultAsync(x => x.Id == visitId, ct);
        var unit = visit is null ? null : await MyUnitAsync(user, visit.UnitId, ct);
        if (visit is null || unit is null)
            return GateResult<GateVisitDto>.Fail(GateError.NotFound, "Visit not found.");
        var now = support.Now;
        var state = GateSupport.VisitState(visit, now);
        if (state != VisitStatuses.PendingApproval)
            return GateResult<GateVisitDto>.Fail(
                GateError.Conflict,
                state switch
                {
                    VisitStatuses.Expired => "This request expired. The guard will call you if the visitor is still waiting.",
                    VisitStatuses.Approved or VisitStatuses.CheckedIn or VisitStatuses.CheckedOut =>
                        "Someone in your flat already approved this visitor.",
                    VisitStatuses.Denied => "Someone in your flat already denied this visitor.",
                    _ => "This visit no longer needs a decision.",
                }
            );
        visit.Status = approve ? VisitStatuses.Approved : VisitStatuses.Denied;
        visit.DecidedAt = now;
        visit.DecidedBy = user;
        visit.DecisionNote = approve ? null : GateSupport.Clean(reason);
        visit.UpdatedAt = now;
        visit.UpdatedBy = user;
        visit.Version = Guid.NewGuid();
        // Tell the other residents of the flat so their pending request disappears with an explanation.
        var others = (await support.UnitResidentUserIdsAsync(visit.UnitId, ct)).Where(x => x != user);
        support.Notify(
            visit.OrganizationId,
            visit.CommunityId,
            others,
            approve ? "GATE_VISITOR_APPROVED" : "GATE_VISITOR_DENIED",
            approve ? "Visitor approved" : "Visitor denied",
            approve
                ? "{{name}} was approved for {{flat}} by another member of your flat."
                : "{{name}} was denied for {{flat}} by another member of your flat.",
            GateSupport.Args(("name", visit.VisitorName), ("flat", unit.Label)),
            "GateVisit",
            visit.Id
        );
        support.Audit(
            visit.OrganizationId,
            visit.CommunityId,
            visit.UnitId,
            user,
            approve ? "gate.visitor_approved" : "gate.visitor_denied",
            new { visit.VisitorName, visit.DecisionNote }
        );
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return GateResult<GateVisitDto>.Fail(
                GateError.Conflict,
                "Someone in your flat answered at the same time. Refresh to see the decision."
            );
        }
        return GateResult<GateVisitDto>.Success(
            support.MapVisit(visit, unit.Label, now, true),
            approve ? "Visitor approved. The guard will let them in." : "Visitor denied. The guard has been told."
        );
    }

    // ---------- Pre-approvals ----------

    public async Task<PagedResult<GatePassDto>> PassesAsync(Guid user, int page, int pageSize, CancellationToken ct)
    {
        var units = await support.MyUnitsAsync(user, ct);
        var ids = units.Select(x => x.UnitId).ToArray();
        var q = db.GatePasses.AsNoTracking().Where(x => ids.Contains(x.UnitId) && x.IsActive);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.ValidFrom).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var labels = units.ToDictionary(x => x.UnitId, x => x.Label);
        var now = support.Now;
        return new()
        {
            Items = rows.Select(x => GateSupport.MapPass(x, labels.GetValueOrDefault(x.UnitId, "?"), now)).ToArray(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<GateResult<GatePassDto>> CreatePassAsync(Guid user, PassRequest r, CancellationToken ct)
    {
        var unit = await MyUnitAsync(user, r.UnitId, ct);
        if (unit is null)
            return GateResult<GatePassDto>.Fail(GateError.NotFound, NotYourFlat);
        var type = r.VisitorType.Trim().ToUpperInvariant();
        if (!VisitorTypes.All.Contains(type))
            return GateResult<GatePassDto>.Fail(GateError.Invalid, "Choose a valid visitor type.");
        var from = r.ValidFrom!.Value;
        var until = r.ValidUntil!.Value;
        var now = support.Now;
        if (until <= from)
            return GateResult<GatePassDto>.Fail(GateError.Invalid, "The end time must be after the start time.");
        if (until <= now)
            return GateResult<GatePassDto>.Fail(GateError.Invalid, "The pass would already be expired.");
        if (until - from > MaxPassLength)
            return GateResult<GatePassDto>.Fail(GateError.Invalid, "A pass can be valid for at most 31 days.");
        var pass = new GatePass
        {
            OrganizationId = unit.OrganizationId,
            CommunityId = unit.CommunityId,
            UnitId = unit.UnitId,
            VisitorType = type,
            VisitorName = r.VisitorName.Trim(),
            VisitorPhone = GateSupport.Clean(r.VisitorPhone),
            Company = GateSupport.Clean(r.Company),
            Code = await support.NewCodeAsync(unit.CommunityId, ct),
            ValidFrom = from,
            ValidUntil = until,
            MaxEntries = r.MaxEntries,
            CreatedBy = user,
        };
        db.GatePasses.Add(pass);
        support.Audit(
            pass.OrganizationId,
            pass.CommunityId,
            pass.UnitId,
            user,
            "gate.pass_created",
            new
            {
                pass.VisitorName,
                pass.VisitorType,
                pass.ValidFrom,
                pass.ValidUntil,
            }
        );
        await db.SaveChangesAsync(ct);
        return GateResult<GatePassDto>.Success(
            GateSupport.MapPass(pass, unit.Label, now),
            "Pre-approval created. Share the code with your visitor."
        );
    }

    public async Task<GateResult<GatePassDto>> CancelPassAsync(Guid user, Guid passId, CancellationToken ct)
    {
        var pass = await db.GatePasses.SingleOrDefaultAsync(x => x.Id == passId && x.IsActive, ct);
        var unit = pass is null ? null : await MyUnitAsync(user, pass.UnitId, ct);
        if (pass is null || unit is null)
            return GateResult<GatePassDto>.Fail(GateError.NotFound, "Pass not found.");
        var now = support.Now;
        if (pass.Status == PassStatuses.Cancelled)
            return GateResult<GatePassDto>.Fail(GateError.Conflict, "This pass is already cancelled.");
        pass.Status = PassStatuses.Cancelled;
        pass.UpdatedAt = now;
        pass.UpdatedBy = user;
        pass.Version = Guid.NewGuid();
        support.Audit(pass.OrganizationId, pass.CommunityId, pass.UnitId, user, "gate.pass_cancelled", new { pass.VisitorName });
        await db.SaveChangesAsync(ct);
        return GateResult<GatePassDto>.Success(GateSupport.MapPass(pass, unit.Label, now), "Pre-approval cancelled.");
    }

    // ---------- Daily help ----------

    public async Task<List<DailyHelpDto>> HelpersAsync(Guid user, CancellationToken ct)
    {
        var ids = (await support.MyUnitsAsync(user, ct)).Select(x => x.UnitId).ToArray();
        var helpers = await db
            .DailyHelps.AsNoTracking()
            .Include(x => x.Units)
            .Where(x => x.IsActive && x.Units.Any(u => u.IsActive && ids.Contains(u.UnitId)))
            .OrderBy(x => x.Name)
            .ToListAsync(ct);
        // Residents only see their own flats among the helper's flats.
        foreach (var h in helpers)
            h.Units = h.Units.Where(u => ids.Contains(u.UnitId)).ToList();
        return await desk.MapHelpersAsync(helpers, ct);
    }

    /// <summary>Adds daily help to the resident's flat. If the same person (same phone) already works in the community, the flat is linked to that record instead.</summary>
    public async Task<GateResult<DailyHelpDto>> AddHelperAsync(Guid user, MyDailyHelpRequest r, CancellationToken ct)
    {
        var unit = await MyUnitAsync(user, r.UnitId, ct);
        if (unit is null)
            return GateResult<DailyHelpDto>.Fail(GateError.NotFound, NotYourFlat);
        var category = r.Category.Trim().ToUpperInvariant();
        if (!DailyHelpCategories.All.Contains(category))
            return GateResult<DailyHelpDto>.Fail(GateError.Invalid, "Choose a valid category.");
        var phone = GateSupport.Clean(r.Phone);
        var help = phone is null
            ? null
            : await db
                .DailyHelps.Include(x => x.Units)
                .SingleOrDefaultAsync(x => x.CommunityId == unit.CommunityId && x.Phone == phone && x.IsActive, ct);
        var linkedExisting = help is not null;
        if (help is null)
        {
            help = new DailyHelp
            {
                OrganizationId = unit.OrganizationId,
                CommunityId = unit.CommunityId,
                Name = r.Name.Trim(),
                Phone = phone,
                Category = category,
                Passcode = await support.NewCodeAsync(unit.CommunityId, ct),
                CreatedBy = user,
            };
            db.DailyHelps.Add(help);
        }
        // A photo is added when the person has none yet (an existing record keeps the one the society already has).
        if (r.PhotoFileId is { } photo && help.PhotoFileId is null)
        {
            if (await support.Files.AttachAsync(photo, FilePurposes.DailyHelpPhoto, user, help.Id, ct) is null)
                return GateResult<DailyHelpDto>.Fail(GateError.Invalid, "The photo was not found. Upload it again.");
            help.PhotoFileId = photo;
        }
        var link = help.Units.SingleOrDefault(x => x.UnitId == unit.UnitId);
        if (link is { IsActive: true })
            return GateResult<DailyHelpDto>.Fail(GateError.Conflict, "This person is already added to your flat.");
        if (link is null)
            // Added through the DbSet: ids are set in code, so EF would otherwise treat a new link as an existing row.
            db.DailyHelpUnits.Add(
                new()
                {
                    DailyHelp = help,
                    UnitId = unit.UnitId,
                    CreatedBy = user,
                }
            );
        else
        {
            link.IsActive = true;
            link.UpdatedAt = support.Now;
            link.UpdatedBy = user;
        }
        support.Audit(unit.OrganizationId, unit.CommunityId, unit.UnitId, user, "gate.help_added", new { help.Name, help.Category });
        await db.SaveChangesAsync(ct);
        var mine = (await HelpersAsync(user, ct)).Single(x => x.Id == help.Id);
        return GateResult<DailyHelpDto>.Success(
            mine,
            linkedExisting
                ? "This person already works in your community; they are now linked to your flat with their existing passcode."
                : "Daily help added. Share the passcode with them."
        );
    }

    public async Task<GateResult<object>> RemoveHelperAsync(Guid user, Guid helpId, Guid unitId, CancellationToken ct)
    {
        var unit = await MyUnitAsync(user, unitId, ct);
        if (unit is null)
            return GateResult<object>.Fail(GateError.NotFound, NotYourFlat);
        var link = await db
            .DailyHelpUnits.Include(x => x.DailyHelp)
            .SingleOrDefaultAsync(x => x.DailyHelpId == helpId && x.UnitId == unitId && x.IsActive, ct);
        if (link is null)
            return GateResult<object>.Fail(GateError.NotFound, "Daily help not found for this flat.");
        link.IsActive = false;
        link.UpdatedAt = support.Now;
        link.UpdatedBy = user;
        support.Audit(unit.OrganizationId, unit.CommunityId, unit.UnitId, user, "gate.help_removed", new { link.DailyHelp.Name });
        await db.SaveChangesAsync(ct);
        return GateResult<object>.Success(new { id = helpId }, "Daily help removed from your flat.");
    }

    public async Task<GateResult<PagedResult<AttendanceDto>>> HelperAttendanceAsync(
        Guid user,
        Guid helpId,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var ids = (await support.MyUnitsAsync(user, ct)).Select(x => x.UnitId).ToArray();
        var works = await db.DailyHelpUnits.AnyAsync(x => x.DailyHelpId == helpId && x.IsActive && ids.Contains(x.UnitId), ct);
        if (!works)
            return GateResult<PagedResult<AttendanceDto>>.Fail(GateError.NotFound, "Daily help not found for your flat.");
        return GateResult<PagedResult<AttendanceDto>>.Success(
            await desk.QueryAttendanceAsync(db.DailyHelpAttendance, helpId, null, page, pageSize, ct)
        );
    }

    // ---------- Vehicles ----------

    public async Task<List<VehicleDto>> VehiclesAsync(Guid user, CancellationToken ct)
    {
        var units = await support.MyUnitsAsync(user, ct);
        var ids = units.Select(x => x.UnitId).ToArray();
        var labels = units.ToDictionary(x => x.UnitId, x => x.Label);
        var rows = await db
            .ResidentVehicles.AsNoTracking()
            .Where(x => ids.Contains(x.UnitId) && x.IsActive)
            .OrderBy(x => x.RegistrationNumber)
            .ToListAsync(ct);
        return rows.Select(x => new VehicleDto(
                x.Id,
                x.UnitId,
                labels.GetValueOrDefault(x.UnitId, "?"),
                x.RegistrationNumber,
                x.VehicleType,
                x.Description
            ))
            .ToList();
    }

    public async Task<GateResult<VehicleDto>> AddVehicleAsync(Guid user, VehicleRequest r, CancellationToken ct)
    {
        var unit = await MyUnitAsync(user, r.UnitId, ct);
        if (unit is null)
            return GateResult<VehicleDto>.Fail(GateError.NotFound, NotYourFlat);
        var type = r.VehicleType.Trim().ToUpperInvariant();
        if (!VehicleTypes.All.Contains(type))
            return GateResult<VehicleDto>.Fail(GateError.Invalid, "Choose a valid vehicle type.");
        var plate = GateSupport.NormalizePlate(r.RegistrationNumber);
        if (plate.Length < 2)
            return GateResult<VehicleDto>.Fail(GateError.Invalid, "Enter the registration number.");
        if (await db.ResidentVehicles.AnyAsync(x => x.CommunityId == unit.CommunityId && x.RegistrationNumber == plate && x.IsActive, ct))
            return GateResult<VehicleDto>.Fail(GateError.Conflict, "This vehicle is already registered in your community.");
        var vehicle = new ResidentVehicle
        {
            OrganizationId = unit.OrganizationId,
            CommunityId = unit.CommunityId,
            UnitId = unit.UnitId,
            RegistrationNumber = plate,
            VehicleType = type,
            Description = GateSupport.Clean(r.Description),
            CreatedBy = user,
        };
        db.ResidentVehicles.Add(vehicle);
        support.Audit(unit.OrganizationId, unit.CommunityId, unit.UnitId, user, "gate.vehicle_added", new { plate });
        await db.SaveChangesAsync(ct);
        return GateResult<VehicleDto>.Success(new(vehicle.Id, unit.UnitId, unit.Label, plate, type, vehicle.Description), "Vehicle added.");
    }

    public async Task<GateResult<object>> RemoveVehicleAsync(Guid user, Guid vehicleId, CancellationToken ct)
    {
        var vehicle = await db.ResidentVehicles.SingleOrDefaultAsync(x => x.Id == vehicleId && x.IsActive, ct);
        var unit = vehicle is null ? null : await MyUnitAsync(user, vehicle.UnitId, ct);
        if (vehicle is null || unit is null)
            return GateResult<object>.Fail(GateError.NotFound, "Vehicle not found.");
        vehicle.IsActive = false;
        vehicle.UpdatedAt = support.Now;
        vehicle.UpdatedBy = user;
        support.Audit(unit.OrganizationId, unit.CommunityId, unit.UnitId, user, "gate.vehicle_removed", new { vehicle.RegistrationNumber });
        await db.SaveChangesAsync(ct);
        return GateResult<object>.Success(new { id = vehicleId }, "Vehicle removed.");
    }

    // ---------- Emergency alerts ----------

    public async Task<GateResult<GateAlertDto>> RaiseAlertAsync(Guid user, AlertRequest r, CancellationToken ct)
    {
        var units = await support.MyUnitsAsync(user, ct);
        var unit = r.UnitId is null ? units.FirstOrDefault() : units.SingleOrDefault(x => x.UnitId == r.UnitId);
        if (unit is null)
            return GateResult<GateAlertDto>.Fail(GateError.NotFound, NotYourFlat);
        var type = r.AlertType.Trim().ToUpperInvariant();
        if (!AlertTypes.All.Contains(type))
            return GateResult<GateAlertDto>.Fail(GateError.Invalid, "Choose a valid alert type.");
        var alert = new GateAlert
        {
            OrganizationId = unit.OrganizationId,
            CommunityId = unit.CommunityId,
            UnitId = unit.UnitId,
            AlertType = type,
            Message = GateSupport.Clean(r.Message),
            RaisedAt = support.Now,
            CreatedBy = user,
        };
        db.GateAlerts.Add(alert);
        support.Audit(unit.OrganizationId, unit.CommunityId, unit.UnitId, user, "gate.alert_raised", new { type, alert.Message });
        await db.SaveChangesAsync(ct);
        return GateResult<GateAlertDto>.Success(GateDeskService.MapAlert(alert, unit.Label), "Alert sent to security.");
    }

    public async Task<List<GateAlertDto>> MyAlertsAsync(Guid user, CancellationToken ct)
    {
        var units = await support.MyUnitsAsync(user, ct);
        var labels = units.ToDictionary(x => x.UnitId, x => x.Label);
        var rows = await db
            .GateAlerts.AsNoTracking()
            .Where(x => x.CreatedBy == user && x.IsActive)
            .OrderByDescending(x => x.RaisedAt)
            .Take(50)
            .ToListAsync(ct);
        return rows.Select(x => GateDeskService.MapAlert(x, x.UnitId is { } u ? labels.GetValueOrDefault(u) : null)).ToList();
    }
}
