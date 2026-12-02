using System.Security.Cryptography;
using System.Text.Json;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Auditing.Entities;
using Dwar.Resident.Api.Modules.Files.Services;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Dwar.Resident.Api.Modules.Notifications.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Gate.Services;

public enum GateError
{
    None,
    NotFound,
    Conflict,
    Invalid,
}

/// <summary>Outcome of a gate operation: a value, or an error kind with a user-facing English message.</summary>
public sealed record GateResult<T>(T? Value, GateError Error = GateError.None, string? Message = null)
{
    public bool Ok => Error == GateError.None;

    public static GateResult<T> Success(T value, string? message = null) => new(value, GateError.None, message);

    public static GateResult<T> Fail(GateError error, string message) => new(default, error, message);
}

/// <summary>Shared look-ups for the gate: flat labels, who lives where, codes, notifications and the audit trail.</summary>
public sealed class GateSupport(ResidentDbContext db, TimeProvider clock, FileLinks? links = null)
{
    /// <summary>Signed links for visitor and daily help photos.</summary>
    public FileLinks Links { get; } = links ?? FileLinks.ForTests(clock);

    /// <summary>Attaches uploaded photos to visits and daily help.</summary>
    public FileAttachments Files => new(db, clock);

    /// <summary>Pending walk-ins with no answer after this long are expired; the guard then follows the society protocol.</summary>
    public static readonly TimeSpan ApprovalTimeout = TimeSpan.FromMinutes(30);

    /// <summary>Delivery and cab visitors inside longer than this are flagged to the guard.</summary>
    public static readonly TimeSpan OverstayAfter = TimeSpan.FromMinutes(30);

    public DateTimeOffset Now => clock.GetUtcNow();

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static string NormalizePlate(string value) => new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    /// <summary>"Tower A · A-101" style labels for flats.</summary>
    public async Task<Dictionary<Guid, string>> UnitLabelsAsync(IEnumerable<Guid> unitIds, CancellationToken ct)
    {
        var ids = unitIds.Distinct().ToArray();
        if (ids.Length == 0)
            return [];
        var rows = await (
            from u in db.Units.AsNoTracking()
            join b0 in db.Buildings.AsNoTracking() on u.BuildingId equals b0.Id into bg
            from b in bg.DefaultIfEmpty()
            where ids.Contains(u.Id)
            select new
            {
                u.Id,
                u.UnitNumber,
                BuildingName = b == null ? null : b.Name,
            }
        ).ToListAsync(ct);
        return rows.ToDictionary(x => x.Id, x => Label(x.BuildingName, x.UnitNumber));
    }

    public static string Label(string? buildingName, string unitNumber) =>
        string.IsNullOrWhiteSpace(buildingName) ? unitNumber : $"{buildingName} · {unitNumber}";

    /// <summary>App users who currently live in the flat (approved registration, active assignment).</summary>
    public async Task<Guid[]> UnitResidentUserIdsAsync(Guid unitId, CancellationToken ct) =>
        await (
            from a in db.ResidentUnitAssignments.AsNoTracking()
            join s in db.ResidentCommunityScopes.AsNoTracking() on a.ResidentScopeId equals s.Id
            join r in db.Residents.AsNoTracking() on a.ResidentId equals r.Id
            where a.UnitId == unitId && a.IsActive && s.IsActive && s.ApprovalStatusCode == "APPROVED" && r.IsActive && r.UserId != null
            select r.UserId!.Value
        )
            .Distinct()
            .ToArrayAsync(ct);

    /// <summary>The flats the signed-in user lives in (approved registration, active assignment).</summary>
    public async Task<List<GateUnitDto>> MyUnitsAsync(Guid userId, CancellationToken ct)
    {
        var rows = await (
            from a in db.ResidentUnitAssignments.AsNoTracking()
            join s in db.ResidentCommunityScopes.AsNoTracking() on a.ResidentScopeId equals s.Id
            join r in db.Residents.AsNoTracking() on a.ResidentId equals r.Id
            join u in db.Units.AsNoTracking() on a.UnitId equals u.Id
            join b0 in db.Buildings.AsNoTracking() on u.BuildingId equals b0.Id into bg
            from b in bg.DefaultIfEmpty()
            where r.UserId == userId && r.IsActive && a.IsActive && s.IsActive && s.ApprovalStatusCode == "APPROVED" && u.IsActive
            select new
            {
                u.Id,
                u.CommunityId,
                u.OrganizationId,
                u.UnitNumber,
                BuildingName = b == null ? null : b.Name,
            }
        ).ToListAsync(ct);
        return rows.DistinctBy(x => x.Id)
            .OrderBy(x => x.BuildingName)
            .ThenBy(x => x.UnitNumber)
            .Select(x => new GateUnitDto(
                x.Id,
                x.CommunityId,
                x.OrganizationId,
                x.UnitNumber,
                x.BuildingName,
                Label(x.BuildingName, x.UnitNumber),
                1
            ))
            .ToList();
    }

    /// <summary>
    /// A random 6-digit code that is not in use in the community by an active pass, a daily help passcode or an
    /// uncollected parcel, so a code typed at the gate always means one thing.
    /// </summary>
    public async Task<string> NewCodeAsync(Guid communityId, CancellationToken ct)
    {
        var now = Now;
        for (var attempt = 0; attempt < 25; attempt++)
        {
            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var taken =
                await db.GatePasses.AnyAsync(
                    x =>
                        x.CommunityId == communityId
                        && x.Code == code
                        && x.IsActive
                        && x.Status == PassStatuses.Active
                        && x.ValidUntil > now,
                    ct
                )
                || await db.DailyHelps.AnyAsync(x => x.CommunityId == communityId && x.Passcode == code && x.IsActive, ct)
                || await db.GateVisits.AnyAsync(
                    x => x.CommunityId == communityId && x.CollectionCode == code && x.Status == VisitStatuses.AtGate,
                    ct
                );
            if (!taken)
                return code;
        }
        throw new InvalidOperationException("Could not generate a free gate code.");
    }

    /// <summary>
    /// Adds an in-app notification for each recipient. Title and message are English templates (keys of
    /// notification-texts.json) with {{arguments}}, so the app and push notifications show them in the user's language.
    /// </summary>
    public void Notify(
        Guid organizationId,
        Guid communityId,
        IEnumerable<Guid> recipients,
        string eventCode,
        string titleKey,
        string messageKey,
        IReadOnlyDictionary<string, string>? args,
        string entityType,
        Guid entityId
    )
    {
        foreach (var user in recipients.Distinct())
            db.InternalNotifications.Add(
                Notifications.Services.Notifications.Build(
                    organizationId,
                    communityId,
                    user,
                    eventCode,
                    titleKey,
                    messageKey,
                    args,
                    entityType,
                    entityId
                )
            );
    }

    public static IReadOnlyDictionary<string, string> Args(params (string Name, string Value)[] values) =>
        values.ToDictionary(x => x.Name, x => x.Value);

    /// <summary>Clock time (HH:mm) for notification texts, in India Standard Time.</summary>
    public string LocalTime(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, Zone).ToString("HH:mm");

    private static readonly TimeZoneInfo Zone = FindZone("Asia/Kolkata");

    private static TimeZoneInfo FindZone(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public void Audit(Guid organizationId, Guid communityId, Guid? unitId, Guid actor, string action, object? after) =>
        db.ResidentAuditEvents.Add(
            new ResidentAuditEvent
            {
                OrganizationId = organizationId,
                CommunityId = communityId,
                UnitId = unitId,
                ActorUserId = actor,
                Action = action,
                AfterValues = after is null ? null : JsonSerializer.Serialize(after),
                OccurredAt = Now,
                CreatedBy = actor,
            }
        );

    public static string VisitorTypeLabel(string type) =>
        type switch
        {
            VisitorTypes.Delivery => "Delivery",
            VisitorTypes.Cab => "Cab",
            VisitorTypes.Service => "Service",
            _ => "Guest",
        };

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    /// <summary>What a user sees for a pass: stored ACTIVE/CANCELLED plus the derived UPCOMING/EXPIRED/USED.</summary>
    public static string PassState(GatePass p, DateTimeOffset now) =>
        p.Status == PassStatuses.Cancelled ? PassStatuses.Cancelled
        : p.UsedEntries >= p.MaxEntries ? PassStatuses.Used
        : now > p.ValidUntil ? PassStatuses.Expired
        : now < p.ValidFrom ? PassStatuses.Upcoming
        : PassStatuses.Active;

    public static GatePassDto MapPass(GatePass p, string label, DateTimeOffset now) =>
        new(
            p.Id,
            p.OrganizationId,
            p.CommunityId,
            p.UnitId,
            label,
            p.VisitorType,
            p.VisitorName,
            p.VisitorPhone,
            p.Company,
            p.Code,
            p.ValidFrom,
            p.ValidUntil,
            p.MaxEntries,
            p.UsedEntries,
            PassState(p, now)
        );

    /// <summary>Pending walk-ins past the timeout read as EXPIRED even before the background sweep stores it.</summary>
    public static string VisitState(GateVisit v, DateTimeOffset now) =>
        v.Status == VisitStatuses.PendingApproval && now - v.RequestedAt > ApprovalTimeout ? VisitStatuses.Expired : v.Status;

    public GateVisitDto MapVisit(GateVisit v, string label, DateTimeOffset now, bool showCollectionCode, int notified = 0) =>
        new(
            v.Id,
            v.OrganizationId,
            v.CommunityId,
            v.UnitId,
            label,
            v.VisitorType,
            v.VisitorName,
            v.VisitorPhone,
            v.Company,
            v.VehicleNumber,
            v.GuestCount,
            VisitState(v, now),
            v.Source,
            v.PassId,
            v.RequestedAt,
            v.DecidedAt,
            v.DecisionNote,
            v.CheckedInAt,
            v.CheckedOutAt,
            showCollectionCode ? v.CollectionCode : null,
            v.CollectedAt,
            v.GateNote,
            v.Status == VisitStatuses.CheckedIn
                && v.VisitorType is VisitorTypes.Delivery or VisitorTypes.Cab
                && v.CheckedInAt is { } inAt
                && now - inAt > OverstayAfter,
            notified,
            Links.Url(v.PhotoFileId)
        );
}
