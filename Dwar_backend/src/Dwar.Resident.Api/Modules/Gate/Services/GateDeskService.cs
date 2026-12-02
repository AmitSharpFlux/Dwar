using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Files.Entities;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Gate.Services;

/// <summary>
/// Guard and admin operations for one community. Every call first checks that the caller may act in the
/// community (organization access + the endpoint's permission in that community, via the Organization API).
/// </summary>
public sealed class GateDeskService(ResidentDbContext db, IExternalDirectory external, GateSupport support)
{
    private const string NoAccess = "Community not found or outside your scope.";

    private async Task<bool> ScopeAsync(Guid o, Guid c, CancellationToken ct) =>
        await external.OrganizationAccessibleAsync(o, ct) && await external.CommunityAccessibleAsync(c, ct);

    // ---------- Flats ----------

    public async Task<GateResult<PagedResult<GateUnitDto>>> SearchUnitsAsync(
        Guid o,
        Guid c,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<PagedResult<GateUnitDto>>.Fail(GateError.NotFound, NoAccess);
        var q =
            from u in db.Units.AsNoTracking()
            join b0 in db.Buildings.AsNoTracking() on u.BuildingId equals b0.Id into bg
            from b in bg.DefaultIfEmpty()
            where u.OrganizationId == o && u.CommunityId == c && u.IsActive
            select new
            {
                u.Id,
                u.UnitNumber,
                BuildingName = b == null ? null : b.Name,
            };
        var s = GateSupport.Clean(search)?.ToUpperInvariant();
        if (s is not null)
            q = q.Where(x => x.UnitNumber.ToUpper().Contains(s) || (x.BuildingName != null && x.BuildingName.ToUpper().Contains(s)));
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(x => x.BuildingName)
            .ThenBy(x => x.UnitNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        var items = new List<GateUnitDto>();
        foreach (var x in rows)
            items.Add(
                new(
                    x.Id,
                    c,
                    o,
                    x.UnitNumber,
                    x.BuildingName,
                    GateSupport.Label(x.BuildingName, x.UnitNumber),
                    (await support.UnitResidentUserIdsAsync(x.Id, ct)).Length
                )
            );
        return GateResult<PagedResult<GateUnitDto>>.Success(
            new()
            {
                Items = items,
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            }
        );
    }

    // ---------- Visitors ----------

    public async Task<GateResult<GateVisitDto>> WalkInAsync(WalkInRequest r, Guid guard, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return GateResult<GateVisitDto>.Fail(GateError.NotFound, NoAccess);
        var type = r.VisitorType.Trim().ToUpperInvariant();
        if (!VisitorTypes.All.Contains(type))
            return GateResult<GateVisitDto>.Fail(GateError.Invalid, "Choose a valid visitor type.");
        if (r.LeaveAtGate && type != VisitorTypes.Delivery)
            return GateResult<GateVisitDto>.Fail(GateError.Invalid, "Only deliveries can be left at the gate.");
        var unit = await db
            .Units.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == r.UnitId && x.OrganizationId == o && x.CommunityId == c && x.IsActive, ct);
        if (unit is null)
            return GateResult<GateVisitDto>.Fail(GateError.NotFound, "Flat not found in this community.");

        var now = support.Now;
        var visit = new GateVisit
        {
            OrganizationId = o,
            CommunityId = c,
            UnitId = unit.Id,
            VisitorType = type,
            VisitorName = r.VisitorName.Trim(),
            VisitorPhone = GateSupport.Clean(r.VisitorPhone),
            Company = GateSupport.Clean(r.Company),
            VehicleNumber = r.VehicleNumber is null ? null : GateSupport.NormalizePlate(r.VehicleNumber),
            GuestCount = r.GuestCount,
            Source = VisitSources.WalkIn,
            RequestedAt = now,
            CreatedBy = guard,
        };
        if (r.PhotoFileId is { } photo)
        {
            if (await support.Files.AttachAsync(photo, FilePurposes.VisitorPhoto, guard, visit.Id, ct) is null)
                return GateResult<GateVisitDto>.Fail(GateError.Invalid, "The photo was not found. Take it again.");
            visit.PhotoFileId = photo;
        }
        var label = (await support.UnitLabelsAsync([unit.Id], ct))[unit.Id];
        var residents = await support.UnitResidentUserIdsAsync(unit.Id, ct);
        var who = visit.Company is null ? visit.VisitorName : $"{visit.VisitorName} ({visit.Company})";
        if (r.LeaveAtGate)
        {
            visit.Status = VisitStatuses.AtGate;
            visit.CollectionCode = await support.NewCodeAsync(c, ct);
            db.GateVisits.Add(visit);
            support.Notify(
                o,
                c,
                residents,
                "GATE_PARCEL_AT_GATE",
                "Parcel left at the gate",
                "A delivery from {{who}} for {{flat}} is at the gate. Collection code: {{code}}.",
                GateSupport.Args(("who", who), ("flat", label), ("code", visit.CollectionCode!)),
                "GateVisit",
                visit.Id
            );
        }
        else
        {
            visit.Status = VisitStatuses.PendingApproval;
            db.GateVisits.Add(visit);
            support.Notify(
                o,
                c,
                residents,
                "GATE_APPROVAL_REQUEST",
                "{{type}} at the gate",
                "{{who}} is at the gate for {{flat}}. Approve or deny entry.",
                GateSupport.Args(("type", GateSupport.VisitorTypeLabel(type)), ("who", who), ("flat", label)),
                "GateVisit",
                visit.Id
            );
        }
        support.Audit(
            o,
            c,
            unit.Id,
            guard,
            r.LeaveAtGate ? "gate.parcel_left" : "gate.visitor_arrived",
            new
            {
                visit.VisitorName,
                visit.VisitorType,
                visit.Company,
            }
        );
        await db.SaveChangesAsync(ct);
        return GateResult<GateVisitDto>.Success(
            support.MapVisit(visit, label, now, showCollectionCode: false, residents.Length),
            residents.Length == 0 ? "Visitor recorded. Nobody in this flat uses the app: call the resident."
                : r.LeaveAtGate ? "Parcel recorded. The resident has the collection code."
                : "Visitor recorded. Waiting for the resident to approve."
        );
    }

    /// <summary>What the guard is dealing with right now: waiting, decided in the last hour, inside, parcels at the gate.</summary>
    public async Task<GateResult<IReadOnlyCollection<GateVisitDto>>> ActiveAsync(Guid o, Guid c, CancellationToken ct)
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<IReadOnlyCollection<GateVisitDto>>.Fail(GateError.NotFound, NoAccess);
        var now = support.Now;
        var recent = now.AddHours(-1);
        var rows = await db
            .GateVisits.AsNoTracking()
            .Where(x =>
                x.OrganizationId == o
                && x.CommunityId == c
                && (
                    x.Status == VisitStatuses.CheckedIn
                    || x.Status == VisitStatuses.AtGate
                    || x.Status == VisitStatuses.PendingApproval
                    || x.Status == VisitStatuses.Approved
                    || ((x.Status == VisitStatuses.Denied || x.Status == VisitStatuses.Expired) && x.RequestedAt > recent)
                )
            )
            .OrderByDescending(x => x.RequestedAt)
            .Take(200)
            .ToListAsync(ct);
        var labels = await support.UnitLabelsAsync(rows.Select(x => x.UnitId), ct);
        return GateResult<IReadOnlyCollection<GateVisitDto>>.Success(
            rows.Select(x => support.MapVisit(x, labels.GetValueOrDefault(x.UnitId, "?"), now, showCollectionCode: false)).ToArray()
        );
    }

    public async Task<GateResult<PagedResult<GateVisitDto>>> LogAsync(
        Guid o,
        Guid c,
        string? status,
        string? type,
        DateOnly? from,
        DateOnly? to,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<PagedResult<GateVisitDto>>.Fail(GateError.NotFound, NoAccess);
        var q = db.GateVisits.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c);
        if (GateSupport.Clean(status) is { } st)
            q = q.Where(x => x.Status == st.ToUpperInvariant());
        if (GateSupport.Clean(type) is { } ty)
            q = q.Where(x => x.VisitorType == ty.ToUpperInvariant());
        if (from is { } f)
        {
            var start = new DateTimeOffset(f.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            q = q.Where(x => x.RequestedAt >= start);
        }
        if (to is { } t)
        {
            var end = new DateTimeOffset(t.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            q = q.Where(x => x.RequestedAt < end);
        }
        if (GateSupport.Clean(search)?.ToUpperInvariant() is { } s)
        {
            var unitIds = db.Units.Where(u => u.CommunityId == c && u.UnitNumber.ToUpper().Contains(s)).Select(u => u.Id);
            q = q.Where(x =>
                x.VisitorName.ToUpper().Contains(s)
                || (x.Company != null && x.Company.ToUpper().Contains(s))
                || (x.VehicleNumber != null && x.VehicleNumber.Contains(s))
                || (x.VisitorPhone != null && x.VisitorPhone.Contains(s))
                || unitIds.Contains(x.UnitId)
            );
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.RequestedAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        var labels = await support.UnitLabelsAsync(rows.Select(x => x.UnitId), ct);
        var now = support.Now;
        return GateResult<PagedResult<GateVisitDto>>.Success(
            new()
            {
                Items = rows.Select(x => support.MapVisit(x, labels.GetValueOrDefault(x.UnitId, "?"), now, showCollectionCode: false))
                    .ToArray(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            }
        );
    }

    public async Task<GateResult<GateVisitDto>> CheckInAsync(Guid id, CheckInRequest r, Guid guard, CancellationToken ct)
    {
        var (visit, error) = await LoadVisitAsync(id, r, ct);
        if (visit is null)
            return error!;
        var now = support.Now;
        var state = GateSupport.VisitState(visit, now);
        if (state == VisitStatuses.Approved) { }
        else if (state is VisitStatuses.PendingApproval or VisitStatuses.Expired && r.ConfirmedByPhone)
        {
            visit.DecidedAt = now;
            visit.DecidedBy = guard;
            visit.DecisionNote = GateSupport.Clean(r.Note) ?? "Resident confirmed by phone.";
        }
        else
            return GateResult<GateVisitDto>.Fail(
                GateError.Conflict,
                state switch
                {
                    VisitStatuses.PendingApproval => "The resident has not approved this visitor yet.",
                    VisitStatuses.Expired => "Nobody approved in time. Call the resident and confirm by phone, or send the visitor away.",
                    VisitStatuses.Denied => "The resident denied entry.",
                    VisitStatuses.CheckedIn => "This visitor is already inside.",
                    _ => "This visit cannot be checked in.",
                }
            );
        visit.Status = VisitStatuses.CheckedIn;
        visit.CheckedInAt = now;
        visit.CheckedInBy = guard;
        Touch(visit, guard, now);
        var label = (await support.UnitLabelsAsync([visit.UnitId], ct))[visit.UnitId];
        support.Notify(
            visit.OrganizationId,
            visit.CommunityId,
            await support.UnitResidentUserIdsAsync(visit.UnitId, ct),
            "GATE_VISITOR_ENTERED",
            "Visitor entered",
            "{{name}} entered for {{flat}}.",
            GateSupport.Args(("name", visit.VisitorName), ("flat", label)),
            "GateVisit",
            visit.Id
        );
        support.Audit(
            visit.OrganizationId,
            visit.CommunityId,
            visit.UnitId,
            guard,
            "gate.visitor_checked_in",
            new { visit.VisitorName, visit.DecisionNote }
        );
        return await SaveVisitAsync(visit, label, now, "Visitor checked in.", ct);
    }

    public async Task<GateResult<GateVisitDto>> CheckOutAsync(Guid id, CommunityOnlyRequest r, Guid guard, CancellationToken ct)
    {
        var (visit, error) = await LoadVisitAsync(id, r, ct);
        if (visit is null)
            return error!;
        if (visit.Status != VisitStatuses.CheckedIn)
            return GateResult<GateVisitDto>.Fail(GateError.Conflict, "This visitor is not inside.");
        var now = support.Now;
        visit.Status = VisitStatuses.CheckedOut;
        visit.CheckedOutAt = now;
        visit.CheckedOutBy = guard;
        Touch(visit, guard, now);
        var label = (await support.UnitLabelsAsync([visit.UnitId], ct))[visit.UnitId];
        support.Notify(
            visit.OrganizationId,
            visit.CommunityId,
            await support.UnitResidentUserIdsAsync(visit.UnitId, ct),
            "GATE_VISITOR_LEFT",
            "Visitor left",
            "{{name}} left ({{flat}}).",
            GateSupport.Args(("name", visit.VisitorName), ("flat", label)),
            "GateVisit",
            visit.Id
        );
        support.Audit(visit.OrganizationId, visit.CommunityId, visit.UnitId, guard, "gate.visitor_checked_out", new { visit.VisitorName });
        return await SaveVisitAsync(visit, label, now, "Visitor checked out.", ct);
    }

    /// <summary>Hand a parcel over: the collector must give the code the resident received.</summary>
    public async Task<GateResult<GateVisitDto>> CollectAsync(Guid id, CodeRequest r, Guid guard, CancellationToken ct)
    {
        var (visit, error) = await LoadVisitAsync(id, r, ct);
        if (visit is null)
            return error!;
        if (visit.Status != VisitStatuses.AtGate)
            return GateResult<GateVisitDto>.Fail(GateError.Conflict, "This parcel is not waiting at the gate.");
        if (visit.CollectionCode != r.Code)
            return GateResult<GateVisitDto>.Fail(GateError.Invalid, "The collection code does not match.");
        var now = support.Now;
        visit.Status = VisitStatuses.Collected;
        visit.CollectedAt = now;
        visit.CollectedBy = guard;
        Touch(visit, guard, now);
        var label = (await support.UnitLabelsAsync([visit.UnitId], ct))[visit.UnitId];
        support.Notify(
            visit.OrganizationId,
            visit.CommunityId,
            await support.UnitResidentUserIdsAsync(visit.UnitId, ct),
            "GATE_PARCEL_COLLECTED",
            "Parcel collected",
            "The parcel from {{who}} for {{flat}} was collected.",
            GateSupport.Args(("who", visit.Company ?? visit.VisitorName), ("flat", label)),
            "GateVisit",
            visit.Id
        );
        support.Audit(visit.OrganizationId, visit.CommunityId, visit.UnitId, guard, "gate.parcel_collected", new { visit.Company });
        return await SaveVisitAsync(visit, label, now, "Parcel handed over.", ct);
    }

    // ---------- Codes ----------

    public async Task<GateResult<CodeMatchDto>> VerifyCodeAsync(CodeRequest r, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return GateResult<CodeMatchDto>.Fail(GateError.NotFound, NoAccess);
        var now = support.Now;
        var pass = await db
            .GatePasses.AsNoTracking()
            .Where(x => x.OrganizationId == o && x.CommunityId == c && x.Code == r.Code && x.IsActive && x.Status == PassStatuses.Active)
            .OrderByDescending(x => x.ValidUntil)
            .FirstOrDefaultAsync(ct);
        if (pass is not null)
        {
            var label = (await support.UnitLabelsAsync([pass.UnitId], ct)).GetValueOrDefault(pass.UnitId, "?");
            var dto = GateSupport.MapPass(pass, label, now);
            return dto.Status switch
            {
                PassStatuses.Active => GateResult<CodeMatchDto>.Success(new("PASS", dto, null, null)),
                PassStatuses.Upcoming => GateResult<CodeMatchDto>.Fail(
                    GateError.Conflict,
                    $"This pass is valid from {pass.ValidFrom:dd MMM HH:mm} (UTC)."
                ),
                PassStatuses.Used => GateResult<CodeMatchDto>.Fail(GateError.Conflict, "This pass has already been used."),
                _ => GateResult<CodeMatchDto>.Fail(GateError.Conflict, "This pass has expired."),
            };
        }
        var help = await db
            .DailyHelps.AsNoTracking()
            .Include(x => x.Units)
            .SingleOrDefaultAsync(x => x.OrganizationId == o && x.CommunityId == c && x.Passcode == r.Code && x.IsActive, ct);
        if (help is not null)
            return GateResult<CodeMatchDto>.Success(new("DAILY_HELP", null, (await MapHelpersAsync([help], ct))[0], null));
        var parcel = await db
            .GateVisits.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.OrganizationId == o && x.CommunityId == c && x.CollectionCode == r.Code && x.Status == VisitStatuses.AtGate,
                ct
            );
        if (parcel is not null)
        {
            var label = (await support.UnitLabelsAsync([parcel.UnitId], ct)).GetValueOrDefault(parcel.UnitId, "?");
            return GateResult<CodeMatchDto>.Success(
                new("PARCEL", null, null, support.MapVisit(parcel, label, now, showCollectionCode: false))
            );
        }
        return GateResult<CodeMatchDto>.Fail(GateError.NotFound, "No pass, daily help or parcel has this code.");
    }

    /// <summary>A pre-approved visitor showed a valid code: let them in and tell the resident.</summary>
    public async Task<GateResult<GateVisitDto>> PassCheckInAsync(Guid passId, PassCheckInRequest r, Guid guard, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return GateResult<GateVisitDto>.Fail(GateError.NotFound, NoAccess);
        var pass = await db.GatePasses.SingleOrDefaultAsync(
            x => x.Id == passId && x.OrganizationId == o && x.CommunityId == c && x.IsActive,
            ct
        );
        if (pass is null)
            return GateResult<GateVisitDto>.Fail(GateError.NotFound, "Pass not found.");
        var now = support.Now;
        if (GateSupport.PassState(pass, now) != PassStatuses.Active)
            return GateResult<GateVisitDto>.Fail(GateError.Conflict, "This pass is not valid now.");
        pass.UsedEntries++;
        pass.Version = Guid.NewGuid();
        pass.UpdatedAt = now;
        pass.UpdatedBy = guard;
        var visit = new GateVisit
        {
            OrganizationId = o,
            CommunityId = c,
            UnitId = pass.UnitId,
            VisitorType = pass.VisitorType,
            VisitorName = pass.VisitorName,
            VisitorPhone = pass.VisitorPhone,
            Company = pass.Company,
            VehicleNumber = r.VehicleNumber is null ? null : GateSupport.NormalizePlate(r.VehicleNumber),
            GuestCount = r.GuestCount,
            Status = VisitStatuses.CheckedIn,
            Source = VisitSources.PreApproved,
            PassId = pass.Id,
            RequestedAt = now,
            DecidedAt = pass.CreatedAt,
            DecidedBy = pass.CreatedBy,
            DecisionNote = "Pre-approved",
            CheckedInAt = now,
            CheckedInBy = guard,
            CreatedBy = guard,
        };
        db.GateVisits.Add(visit);
        var label = (await support.UnitLabelsAsync([pass.UnitId], ct))[pass.UnitId];
        support.Notify(
            o,
            c,
            await support.UnitResidentUserIdsAsync(pass.UnitId, ct),
            "GATE_VISITOR_ENTERED",
            "Visitor entered",
            "{{name}} entered for {{flat}} with your pre-approval.",
            GateSupport.Args(("name", pass.VisitorName), ("flat", label)),
            "GateVisit",
            visit.Id
        );
        support.Audit(o, c, pass.UnitId, guard, "gate.pass_used", new { pass.VisitorName, pass.Code });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return GateResult<GateVisitDto>.Fail(GateError.Conflict, "The pass changed at the same time. Try again.");
        }
        return GateResult<GateVisitDto>.Success(support.MapVisit(visit, label, now, false), "Visitor checked in.");
    }

    public async Task<GateResult<PagedResult<GatePassDto>>> PassesAsync(
        Guid o,
        Guid c,
        bool activeOnly,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<PagedResult<GatePassDto>>.Fail(GateError.NotFound, NoAccess);
        var now = support.Now;
        var q = db.GatePasses.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive);
        if (activeOnly)
            q = q.Where(x => x.Status == PassStatuses.Active && x.ValidUntil >= now && x.UsedEntries < x.MaxEntries);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.ValidFrom).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var labels = await support.UnitLabelsAsync(rows.Select(x => x.UnitId), ct);
        return GateResult<PagedResult<GatePassDto>>.Success(
            new()
            {
                Items = rows.Select(x => GateSupport.MapPass(x, labels.GetValueOrDefault(x.UnitId, "?"), now)).ToArray(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            }
        );
    }

    // ---------- Daily help ----------

    public async Task<GateResult<GateResultInfo<DailyHelpDto>>> HelpAttendanceToggleAsync(
        Guid helpId,
        CommunityOnlyRequest r,
        Guid guard,
        CancellationToken ct
    )
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return GateResult<GateResultInfo<DailyHelpDto>>.Fail(GateError.NotFound, NoAccess);
        var help = await db
            .DailyHelps.Include(x => x.Units)
            .SingleOrDefaultAsync(x => x.Id == helpId && x.OrganizationId == o && x.CommunityId == c && x.IsActive, ct);
        if (help is null)
            return GateResult<GateResultInfo<DailyHelpDto>>.Fail(GateError.NotFound, "Daily help not found.");
        var now = support.Now;
        var open = await db.DailyHelpAttendance.SingleOrDefaultAsync(
            x => x.DailyHelpId == help.Id && x.CheckedOutAt == null && x.IsActive,
            ct
        );
        string action;
        if (open is null)
        {
            db.DailyHelpAttendance.Add(
                new()
                {
                    OrganizationId = o,
                    CommunityId = c,
                    DailyHelpId = help.Id,
                    CheckedInAt = now,
                    CheckedInBy = guard,
                    CreatedBy = guard,
                }
            );
            action = "entered";
        }
        else
        {
            open.CheckedOutAt = now;
            open.CheckedOutBy = guard;
            open.UpdatedAt = now;
            open.UpdatedBy = guard;
            action = "left";
        }
        var unitIds = help.Units.Where(x => x.IsActive).Select(x => x.UnitId).ToArray();
        var recipients = new List<Guid>();
        foreach (var unitId in unitIds)
            recipients.AddRange(await support.UnitResidentUserIdsAsync(unitId, ct));
        support.Notify(
            o,
            c,
            recipients,
            action == "entered" ? "GATE_HELP_IN" : "GATE_HELP_OUT",
            action == "entered" ? "Daily help entered" : "Daily help left",
            action == "entered" ? "{{name}} entered at {{time}}." : "{{name}} left at {{time}}.",
            GateSupport.Args(("name", help.Name), ("time", support.LocalTime(now))),
            "DailyHelp",
            help.Id
        );
        support.Audit(
            o,
            c,
            unitIds.FirstOrDefault() is var u && u != Guid.Empty ? u : null,
            guard,
            action == "entered" ? "gate.help_checked_in" : "gate.help_checked_out",
            new { help.Name }
        );
        await db.SaveChangesAsync(ct);
        var dto = (await MapHelpersAsync([help], ct))[0];
        return GateResult<GateResultInfo<DailyHelpDto>>.Success(
            new(dto, action),
            action == "entered" ? $"{help.Name} checked in." : $"{help.Name} checked out."
        );
    }

    public async Task<GateResult<IReadOnlyCollection<DailyHelpDto>>> HelpersInsideAsync(Guid o, Guid c, CancellationToken ct)
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<IReadOnlyCollection<DailyHelpDto>>.Fail(GateError.NotFound, NoAccess);
        var insideIds = db
            .DailyHelpAttendance.Where(x => x.CommunityId == c && x.CheckedOutAt == null && x.IsActive)
            .Select(x => x.DailyHelpId);
        var helpers = await db
            .DailyHelps.AsNoTracking()
            .Include(x => x.Units)
            .Where(x => insideIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync(ct);
        return GateResult<IReadOnlyCollection<DailyHelpDto>>.Success(await MapHelpersAsync(helpers, ct));
    }

    public async Task<GateResult<PagedResult<DailyHelpDto>>> HelpersAsync(
        Guid o,
        Guid c,
        string? search,
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<PagedResult<DailyHelpDto>>.Fail(GateError.NotFound, NoAccess);
        var q = db.DailyHelps.AsNoTracking().Include(x => x.Units).Where(x => x.OrganizationId == o && x.CommunityId == c);
        if (!includeInactive)
            q = q.Where(x => x.IsActive);
        if (GateSupport.Clean(search)?.ToUpperInvariant() is { } s)
            q = q.Where(x => x.Name.ToUpper().Contains(s) || (x.Phone != null && x.Phone.Contains(s)) || x.Category.Contains(s));
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return GateResult<PagedResult<DailyHelpDto>>.Success(
            new()
            {
                Items = await MapHelpersAsync(rows, ct),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            }
        );
    }

    public async Task<GateResult<DailyHelpDto>> CreateHelperAsync(AdminDailyHelpRequest r, Guid actor, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return GateResult<DailyHelpDto>.Fail(GateError.NotFound, NoAccess);
        var category = r.Category.Trim().ToUpperInvariant();
        if (!DailyHelpCategories.All.Contains(category))
            return GateResult<DailyHelpDto>.Fail(GateError.Invalid, "Choose a valid category.");
        var unitIds = r.UnitIds.Distinct().ToArray();
        var validUnits = await db.Units.CountAsync(
            x => unitIds.Contains(x.Id) && x.OrganizationId == o && x.CommunityId == c && x.IsActive,
            ct
        );
        if (validUnits != unitIds.Length)
            return GateResult<DailyHelpDto>.Fail(GateError.Invalid, "One or more flats are not in this community.");
        var help = new DailyHelp
        {
            OrganizationId = o,
            CommunityId = c,
            Name = r.Name.Trim(),
            Phone = GateSupport.Clean(r.Phone),
            Category = category,
            Passcode = await support.NewCodeAsync(c, ct),
            CreatedBy = actor,
        };
        if (r.PhotoFileId is { } photo)
        {
            if (await support.Files.AttachAsync(photo, FilePurposes.DailyHelpPhoto, actor, help.Id, ct) is null)
                return GateResult<DailyHelpDto>.Fail(GateError.Invalid, "The photo was not found. Upload it again.");
            help.PhotoFileId = photo;
        }
        foreach (var unitId in unitIds)
            help.Units.Add(new() { UnitId = unitId, CreatedBy = actor });
        db.DailyHelps.Add(help);
        support.Audit(
            o,
            c,
            unitIds.FirstOrDefault() is var u && u != Guid.Empty ? u : null,
            actor,
            "gate.help_registered",
            new { help.Name, help.Category }
        );
        await db.SaveChangesAsync(ct);
        return GateResult<DailyHelpDto>.Success((await MapHelpersAsync([help], ct))[0], "Daily help registered.");
    }

    public async Task<GateResult<DailyHelpDto>> UpdateHelperAsync(Guid id, AdminDailyHelpRequest r, Guid actor, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return GateResult<DailyHelpDto>.Fail(GateError.NotFound, NoAccess);
        var help = await db
            .DailyHelps.Include(x => x.Units)
            .SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == o && x.CommunityId == c, ct);
        if (help is null)
            return GateResult<DailyHelpDto>.Fail(GateError.NotFound, "Daily help not found.");
        var category = r.Category.Trim().ToUpperInvariant();
        if (!DailyHelpCategories.All.Contains(category))
            return GateResult<DailyHelpDto>.Fail(GateError.Invalid, "Choose a valid category.");
        var unitIds = r.UnitIds.Distinct().ToArray();
        var validUnits = await db.Units.CountAsync(
            x => unitIds.Contains(x.Id) && x.OrganizationId == o && x.CommunityId == c && x.IsActive,
            ct
        );
        if (validUnits != unitIds.Length)
            return GateResult<DailyHelpDto>.Fail(GateError.Invalid, "One or more flats are not in this community.");
        var (photoId, photoError) = await support.Files.ReplacePhotoAsync(
            help.PhotoFileId,
            r.PhotoFileId,
            r.RemovePhoto,
            FilePurposes.DailyHelpPhoto,
            actor,
            help.Id,
            ct
        );
        if (photoError is not null)
            return GateResult<DailyHelpDto>.Fail(GateError.Invalid, photoError);
        help.PhotoFileId = photoId;
        var now = support.Now;
        help.Name = r.Name.Trim();
        help.Phone = GateSupport.Clean(r.Phone);
        help.Category = category;
        help.UpdatedAt = now;
        help.UpdatedBy = actor;
        foreach (var link in help.Units)
        {
            var keep = unitIds.Contains(link.UnitId);
            if (link.IsActive != keep)
            {
                link.IsActive = keep;
                link.UpdatedAt = now;
                link.UpdatedBy = actor;
            }
        }
        foreach (var unitId in unitIds.Where(x => help.Units.All(l => l.UnitId != x)).ToArray())
            // Added through the DbSet: ids are set in code, so EF would otherwise treat a new link as an existing row.
            db.DailyHelpUnits.Add(
                new()
                {
                    DailyHelp = help,
                    UnitId = unitId,
                    CreatedBy = actor,
                }
            );
        support.Audit(o, c, null, actor, "gate.help_updated", new { help.Name, help.Category });
        await db.SaveChangesAsync(ct);
        return GateResult<DailyHelpDto>.Success((await MapHelpersAsync([help], ct))[0], "Daily help updated.");
    }

    public async Task<GateResult<DailyHelpDto>> SetHelperActiveAsync(Guid id, Guid o, Guid c, bool active, Guid actor, CancellationToken ct)
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<DailyHelpDto>.Fail(GateError.NotFound, NoAccess);
        var help = await db
            .DailyHelps.Include(x => x.Units)
            .SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == o && x.CommunityId == c, ct);
        if (help is null)
            return GateResult<DailyHelpDto>.Fail(GateError.NotFound, "Daily help not found.");
        if (help.IsActive != active)
        {
            if (
                active
                && await db.DailyHelps.AnyAsync(x => x.CommunityId == c && x.Passcode == help.Passcode && x.IsActive && x.Id != help.Id, ct)
            )
                help.Passcode = await support.NewCodeAsync(c, ct);
            help.IsActive = active;
            help.UpdatedAt = support.Now;
            help.UpdatedBy = actor;
            support.Audit(o, c, null, actor, active ? "gate.help_reactivated" : "gate.help_deactivated", new { help.Name });
            await db.SaveChangesAsync(ct);
        }
        return GateResult<DailyHelpDto>.Success(
            (await MapHelpersAsync([help], ct))[0],
            active ? "Daily help reactivated." : "Daily help deactivated."
        );
    }

    public async Task<GateResult<PagedResult<AttendanceDto>>> AttendanceAsync(
        Guid o,
        Guid c,
        Guid? helpId,
        DateOnly? date,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<PagedResult<AttendanceDto>>.Fail(GateError.NotFound, NoAccess);
        return GateResult<PagedResult<AttendanceDto>>.Success(
            await QueryAttendanceAsync(
                db.DailyHelpAttendance.Where(x => x.OrganizationId == o && x.CommunityId == c),
                helpId,
                date,
                page,
                pageSize,
                ct
            )
        );
    }

    internal async Task<PagedResult<AttendanceDto>> QueryAttendanceAsync(
        IQueryable<DailyHelpAttendance> q,
        Guid? helpId,
        DateOnly? date,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        q = q.Where(x => x.IsActive);
        if (helpId.HasValue)
            q = q.Where(x => x.DailyHelpId == helpId);
        if (date is { } d)
        {
            var start = new DateTimeOffset(d.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = start.AddDays(1);
            q = q.Where(x => x.CheckedInAt >= start && x.CheckedInAt < end);
        }
        var total = await q.CountAsync(ct);
        var rows = await (
            from a in q
            join h in db.DailyHelps on a.DailyHelpId equals h.Id
            orderby a.CheckedInAt descending
            select new AttendanceDto(a.Id, a.DailyHelpId, h.Name, h.Category, a.CheckedInAt, a.CheckedOutAt)
        )
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return new()
        {
            Items = rows,
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    internal async Task<List<DailyHelpDto>> MapHelpersAsync(IReadOnlyCollection<DailyHelp> helpers, CancellationToken ct)
    {
        var ids = helpers.Select(x => x.Id).ToArray();
        var attendance = await db
            .DailyHelpAttendance.AsNoTracking()
            .Where(x => ids.Contains(x.DailyHelpId) && x.IsActive)
            .GroupBy(x => x.DailyHelpId)
            .Select(g => new
            {
                Id = g.Key,
                Inside = g.Any(x => x.CheckedOutAt == null),
                Last = g.Max(x => x.CheckedInAt),
            })
            .ToListAsync(ct);
        var byId = attendance.ToDictionary(x => x.Id);
        var labels = await support.UnitLabelsAsync(helpers.SelectMany(x => x.Units.Where(u => u.IsActive).Select(u => u.UnitId)), ct);
        return helpers
            .Select(h => new DailyHelpDto(
                h.Id,
                h.OrganizationId,
                h.CommunityId,
                h.Name,
                h.Phone,
                h.Category,
                h.Passcode,
                h.Units.Where(u => u.IsActive).Select(u => new GateUnitRefDto(u.UnitId, labels.GetValueOrDefault(u.UnitId, "?"))).ToArray(),
                byId.GetValueOrDefault(h.Id)?.Inside ?? false,
                byId.GetValueOrDefault(h.Id)?.Last,
                h.IsActive,
                support.Links.Url(h.PhotoFileId)
            ))
            .ToList();
    }

    // ---------- Vehicles ----------

    public async Task<GateResult<PagedResult<VehicleDto>>> VehiclesAsync(
        Guid o,
        Guid c,
        string? number,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<PagedResult<VehicleDto>>.Fail(GateError.NotFound, NoAccess);
        var q = db.ResidentVehicles.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive);
        if (GateSupport.Clean(number) is { } n)
        {
            var plate = GateSupport.NormalizePlate(n);
            q = q.Where(x => x.RegistrationNumber.Contains(plate));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(x => x.RegistrationNumber).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var labels = await support.UnitLabelsAsync(rows.Select(x => x.UnitId), ct);
        return GateResult<PagedResult<VehicleDto>>.Success(
            new()
            {
                Items = rows.Select(x => new VehicleDto(
                        x.Id,
                        x.UnitId,
                        labels.GetValueOrDefault(x.UnitId, "?"),
                        x.RegistrationNumber,
                        x.VehicleType,
                        x.Description
                    ))
                    .ToArray(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            }
        );
    }

    // ---------- Alerts ----------

    public async Task<GateResult<PagedResult<GateAlertDto>>> AlertsAsync(
        Guid o,
        Guid c,
        bool openOnly,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        if (!await ScopeAsync(o, c, ct))
            return GateResult<PagedResult<GateAlertDto>>.Fail(GateError.NotFound, NoAccess);
        var q = db.GateAlerts.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive);
        if (openOnly)
            q = q.Where(x => x.Status != AlertStatuses.Resolved);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.RaisedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var labels = await support.UnitLabelsAsync(rows.Where(x => x.UnitId.HasValue).Select(x => x.UnitId!.Value), ct);
        return GateResult<PagedResult<GateAlertDto>>.Success(
            new()
            {
                Items = rows.Select(x => MapAlert(x, x.UnitId is { } u ? labels.GetValueOrDefault(u) : null)).ToArray(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            }
        );
    }

    public async Task<GateResult<GateAlertDto>> UpdateAlertAsync(
        Guid id,
        CommunityOnlyRequest r,
        string newStatus,
        Guid actor,
        CancellationToken ct
    )
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return GateResult<GateAlertDto>.Fail(GateError.NotFound, NoAccess);
        var alert = await db.GateAlerts.SingleOrDefaultAsync(
            x => x.Id == id && x.OrganizationId == o && x.CommunityId == c && x.IsActive,
            ct
        );
        if (alert is null)
            return GateResult<GateAlertDto>.Fail(GateError.NotFound, "Alert not found.");
        if (alert.Status == AlertStatuses.Resolved)
            return GateResult<GateAlertDto>.Fail(GateError.Conflict, "This alert is already resolved.");
        var now = support.Now;
        if (newStatus == AlertStatuses.Acknowledged)
        {
            if (alert.Status == AlertStatuses.Acknowledged)
                return GateResult<GateAlertDto>.Fail(GateError.Conflict, "This alert is already acknowledged.");
            alert.AcknowledgedAt = now;
            alert.AcknowledgedBy = actor;
        }
        else
        {
            alert.AcknowledgedAt ??= now;
            alert.AcknowledgedBy ??= actor;
            alert.ResolvedAt = now;
            alert.ResolvedBy = actor;
        }
        alert.Status = newStatus;
        alert.UpdatedAt = now;
        alert.UpdatedBy = actor;
        if (alert.CreatedBy is { } raisedBy)
            support.Notify(
                o,
                c,
                [raisedBy],
                newStatus == AlertStatuses.Acknowledged ? "GATE_ALERT_ACKNOWLEDGED" : "GATE_ALERT_RESOLVED",
                newStatus == AlertStatuses.Acknowledged ? "Security is responding" : "Alert resolved",
                newStatus == AlertStatuses.Acknowledged
                    ? "Security has seen your alert and is on the way."
                    : "Security marked your alert as resolved.",
                null,
                "GateAlert",
                alert.Id
            );
        support.Audit(
            o,
            c,
            alert.UnitId,
            actor,
            newStatus == AlertStatuses.Acknowledged ? "gate.alert_acknowledged" : "gate.alert_resolved",
            new { alert.AlertType }
        );
        await db.SaveChangesAsync(ct);
        var label = alert.UnitId is { } u ? (await support.UnitLabelsAsync([u], ct)).GetValueOrDefault(u) : null;
        return GateResult<GateAlertDto>.Success(
            MapAlert(alert, label),
            newStatus == AlertStatuses.Acknowledged ? "Alert acknowledged." : "Alert resolved."
        );
    }

    internal static GateAlertDto MapAlert(GateAlert x, string? label) =>
        new(
            x.Id,
            x.OrganizationId,
            x.CommunityId,
            x.UnitId,
            label,
            x.AlertType,
            x.Message,
            x.Status,
            x.RaisedAt,
            x.AcknowledgedAt,
            x.ResolvedAt
        );

    // ---------- helpers ----------

    private async Task<(GateVisit? Visit, GateResult<GateVisitDto>? Error)> LoadVisitAsync(
        Guid id,
        CommunityScopedRequest r,
        CancellationToken ct
    )
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await ScopeAsync(o, c, ct))
            return (null, GateResult<GateVisitDto>.Fail(GateError.NotFound, NoAccess));
        var visit = await db.GateVisits.SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == o && x.CommunityId == c, ct);
        return visit is null ? (null, GateResult<GateVisitDto>.Fail(GateError.NotFound, "Visit not found.")) : (visit, null);
    }

    private static void Touch(GateVisit v, Guid actor, DateTimeOffset now)
    {
        v.UpdatedAt = now;
        v.UpdatedBy = actor;
        v.Version = Guid.NewGuid();
    }

    private async Task<GateResult<GateVisitDto>> SaveVisitAsync(
        GateVisit visit,
        string label,
        DateTimeOffset now,
        string message,
        CancellationToken ct
    )
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return GateResult<GateVisitDto>.Fail(
                GateError.Conflict,
                "Someone else updated this visit at the same time. Refresh and try again."
            );
        }
        return GateResult<GateVisitDto>.Success(support.MapVisit(visit, label, now, false), message);
    }
}

/// <summary>A value plus what happened (for toggles such as daily help check-in/out).</summary>
public sealed record GateResultInfo<T>(T Item, string Action);
