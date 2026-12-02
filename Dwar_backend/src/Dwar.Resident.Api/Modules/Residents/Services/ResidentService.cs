using System.Text.Json;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Auditing.Entities;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Notifications.Entities;
using Dwar.Resident.Api.Modules.Residents.Dtos;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Dwar.Resident.Api.Modules.Residents.Repositories;
using Dwar.Resident.Api.Modules.Units.Repositories;

namespace Dwar.Resident.Api.Modules.Residents.Services;

public sealed class ResidentService(
    IResidentRepository repo,
    IUnitRepository units,
    IExternalDirectory external,
    IUnitOfWork uow,
    RegistrationEmails? emails = null
) : IResidentService
{
    private static readonly Guid Pending = Guid.Parse("51000000-0000-0000-0000-000000000041"),
        Approved = Guid.Parse("51000000-0000-0000-0000-000000000042"),
        Rejected = Guid.Parse("51000000-0000-0000-0000-000000000043"),
        Inactive = Guid.Parse("51000000-0000-0000-0000-000000000044");

    public async Task<PagedResult<ResidentDto>> SearchAsync(Guid o, Guid c, string? s, int p, int ps, bool contacts, CancellationToken ct)
    {
        if (!await Scope(o, c, ct))
            return new() { Page = p, PageSize = ps };
        var (items, count) = await repo.SearchAsync(o, c, s, p, ps, ct);
        return new()
        {
            Items = items.Select(x => Map(x, contacts)).ToArray(),
            TotalCount = count,
            Page = p,
            PageSize = ps,
        };
    }

    public async Task<ResidentDto?> GetAsync(Guid id, Guid o, Guid c, bool contacts, CancellationToken ct) =>
        await Scope(o, c, ct) && await repo.GetScopeAsync(id, o, c, false, ct) is { } x ? Map(x, contacts) : null;

    public async Task<ResidentDto?> CreateAsync(ResidentCreateRequest r, Guid actor, CancellationToken ct)
    {
        if (
            !await Scope(r.OrganizationId!.Value, r.CommunityId!.Value, ct)
            || !await external.LookupValueExistsAsync(r.ResidentTypeId!.Value, ct)
            // A resident registering themselves is the signed-in user, so they exist; only check other users' ids.
            || r.UserId.HasValue && r.UserId.Value != actor && !await external.UserExistsAsync(r.UserId.Value, ct)
        )
            return null;
        ResidentProfile resident;
        if (r.UserId.HasValue && await repo.GetByUserAsync(r.UserId.Value, true, ct) is { } existing)
            resident = existing;
        else
        {
            resident = new()
            {
                UserId = r.UserId,
                FirstName = r.FirstName.Trim(),
                LastName = r.LastName.Trim(),
                Email = r.Email?.Trim().ToLowerInvariant(),
                Phone = r.Phone?.Trim(),
                ResidentTypeId = r.ResidentTypeId.Value,
                CreatedBy = actor,
            };
            repo.AddResident(resident);
        }
        var scope = new ResidentCommunityScope
        {
            Resident = resident,
            OrganizationId = r.OrganizationId.Value,
            CommunityId = r.CommunityId.Value,
            ApprovalStatusId = Pending,
            ApprovalStatusCode = "PENDING",
            CreatedBy = actor,
        };
        repo.AddScope(scope);
        Events(scope, resident, "resident.registration.submitted", actor, null, new { status = "PENDING" });
        await uow.SaveChangesAsync(ct);
        return Map(scope, true);
    }

    public async Task<ResidentDto?> UpdateAsync(Guid id, Guid o, Guid c, ResidentUpdateRequest r, Guid actor, CancellationToken ct)
    {
        if (!await Scope(o, c, ct) || !await external.LookupValueExistsAsync(r.ResidentTypeId!.Value, ct))
            return null;
        var scope = await repo.GetScopeAsync(id, o, c, true, ct);
        if (scope is null)
            return null;
        var before = new { scope.Resident.FirstName, scope.Resident.LastName };
        scope.Resident.FirstName = r.FirstName.Trim();
        scope.Resident.LastName = r.LastName.Trim();
        scope.Resident.Email = r.Email?.Trim().ToLowerInvariant();
        scope.Resident.Phone = r.Phone?.Trim();
        scope.Resident.ResidentTypeId = r.ResidentTypeId.Value;
        scope.Resident.UpdatedAt = DateTimeOffset.UtcNow;
        scope.Resident.UpdatedBy = actor;
        Audit(scope, actor, "resident.updated", before, new { scope.Resident.FirstName, scope.Resident.LastName });
        await uow.SaveChangesAsync(ct);
        return Map(scope, true);
    }

    public async Task<bool> TransitionAsync(Guid id, Guid o, Guid c, string action, string? reason, Guid actor, CancellationToken ct)
    {
        if (!await Scope(o, c, ct))
            return false;
        var s = await repo.GetScopeAsync(id, o, c, true, ct);
        if (s is null)
            return false;
        var next = (s.ApprovalStatusCode, action.ToUpperInvariant()) switch
        {
            ("PENDING", "APPROVE") => (Approved, "APPROVED"),
            ("PENDING", "REJECT") => (Rejected, "REJECTED"),
            ("REJECTED", "RESUBMIT") => (Pending, "PENDING"),
            ("APPROVED", "DEACTIVATE") => (Inactive, "INACTIVE"),
            ("INACTIVE", "REACTIVATE") => (Approved, "APPROVED"),
            _ => (Guid.Empty, string.Empty),
        };
        if (next.Item1 == Guid.Empty || next.Item2 == "REJECTED" && string.IsNullOrWhiteSpace(reason))
            return false;
        var before = s.ApprovalStatusCode;
        s.ApprovalStatusId = next.Item1;
        s.ApprovalStatusCode = next.Item2;
        s.RejectionReason = next.Item2 == "REJECTED" ? reason!.Trim() : null;
        s.ApprovedAt = next.Item2 == "APPROVED" ? DateTimeOffset.UtcNow : null;
        s.ApprovedBy = next.Item2 == "APPROVED" ? actor : null;
        s.UpdatedAt = DateTimeOffset.UtcNow;
        s.UpdatedBy = actor;
        Events(
            s,
            s.Resident,
            $"resident.registration.{next.Item2.ToLowerInvariant()}",
            actor,
            new { status = before },
            new { status = next.Item2, reason = s.RejectionReason }
        );
        // Decisions on a new registration are emailed (re-activation and resubmission are not).
        if (emails is not null && before == "PENDING")
            await emails.QueueAsync(s.Resident, next.Item2, s.RejectionReason, actor, ct);
        await uow.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyCollection<AssignmentDto>> AssignmentsAsync(Guid id, Guid o, Guid c, CancellationToken ct)
    {
        if (!await Scope(o, c, ct))
            return [];
        return (await repo.AssignmentsAsync(id, o, c, ct)).Select(Map).ToArray();
    }

    public async Task<AssignmentDto?> AssignAsync(Guid id, Guid o, Guid c, AssignmentRequest r, Guid actor, CancellationToken ct)
    {
        if (
            !await Scope(o, c, ct)
            || !await external.LookupValueExistsAsync(r.RelationshipTypeId!.Value, ct)
            || r.EndDate.HasValue && r.EndDate < r.StartDate
        )
            return null;
        var scope = await repo.GetScopeAsync(id, o, c, true, ct);
        var unit = await units.GetAsync(r.UnitId!.Value, o, c, false, ct);
        if (
            scope is null
            || unit is null
            || scope.ApprovalStatusCode != "APPROVED"
            || await repo.ActiveAssignmentExistsAsync(id, unit.Id, ct)
        )
            return null;
        var a = new ResidentUnitAssignment
        {
            ResidentScope = scope,
            ResidentId = id,
            UnitId = unit.Id,
            RelationshipTypeId = r.RelationshipTypeId.Value,
            IsPrimaryContact = r.IsPrimaryContact,
            StartDate = r.StartDate!.Value,
            EndDate = r.EndDate,
            CreatedBy = actor,
        };
        repo.AddAssignment(a);
        Events(
            scope,
            scope.Resident,
            "resident.unit.assigned",
            actor,
            null,
            new { unitId = unit.Id, assignmentId = a.Id },
            unit.UnitNumber
        );
        await uow.SaveChangesAsync(ct);
        return Map(a);
    }

    public async Task<bool> RemoveAssignmentAsync(Guid r, Guid a, Guid o, Guid c, Guid actor, CancellationToken ct)
    {
        if (!await Scope(o, c, ct))
            return false;
        var item = await repo.GetAssignmentAsync(a, r, true, ct);
        if (item is null || item.ResidentScope.OrganizationId != o || item.ResidentScope.CommunityId != c)
            return false;
        item.IsActive = false;
        item.EndDate = DateOnly.FromDateTime(DateTime.UtcNow);
        item.UpdatedAt = DateTimeOffset.UtcNow;
        item.UpdatedBy = actor;
        var removedUnit = await units.GetAsync(item.UnitId, o, c, false, ct, includeInactive: true);
        Events(
            item.ResidentScope,
            item.ResidentScope.Resident,
            "resident.unit.removed",
            actor,
            null,
            new { item.UnitId, assignmentId = item.Id },
            removedUnit?.UnitNumber
        );
        await uow.SaveChangesAsync(ct);
        return true;
    }

    public async Task<ResidentDto?> MyProfileAsync(Guid user, CancellationToken ct)
    {
        var resident = await repo.GetByUserAsync(user, false, ct);
        var scope = resident?.Scopes.FirstOrDefault(x => x.IsActive);
        return scope is null ? null : Map(scope, true);
    }

    private async Task<bool> Scope(Guid o, Guid c, CancellationToken ct) =>
        await external.OrganizationAccessibleAsync(o, ct) && await external.CommunityAccessibleAsync(c, ct);

    /// <summary>Texts the resident sees (in their app language) for each registration and flat event.</summary>
    private static readonly Dictionary<string, (string Title, string Message)> EventTexts = new()
    {
        ["resident.registration.submitted"] = ("Registration submitted", "Your registration is waiting for approval."),
        ["resident.registration.approved"] = ("Registration approved", "Your registration was approved. Welcome!"),
        ["resident.registration.rejected"] = ("Registration rejected", "Your registration was rejected. Reason: {{reason}}"),
        ["resident.registration.pending"] = ("Registration resubmitted", "Your registration is waiting for review again."),
        ["resident.registration.inactive"] = (
            "Resident access deactivated",
            "Your resident access was deactivated. Contact your community administrator."
        ),
        ["resident.unit.assigned"] = ("Flat assigned", "{{flat}} is now linked to your profile."),
        ["resident.unit.removed"] = ("Flat removed", "{{flat}} was removed from your profile."),
    };

    private void Events(
        ResidentCommunityScope s,
        ResidentProfile r,
        string code,
        Guid actor,
        object? before,
        object? after,
        string? flat = null
    )
    {
        Audit(s, actor, code, before, after);
        if (r.UserId is { } recipient && EventTexts.TryGetValue(code, out var text))
            repo.AddEvent(
                Notifications.Services.Notifications.Build(
                    s.OrganizationId,
                    s.CommunityId,
                    recipient,
                    code,
                    text.Title,
                    text.Message,
                    new Dictionary<string, string> { ["reason"] = s.RejectionReason ?? string.Empty, ["flat"] = flat ?? string.Empty },
                    "resident",
                    r.Id,
                    actor
                )
            );
        repo.AddEvent(
            new IntegrationOutbox
            {
                EventType = code,
                AggregateType = "resident",
                AggregateId = r.Id,
                Payload = JsonSerializer.Serialize(
                    new
                    {
                        residentId = r.Id,
                        s.OrganizationId,
                        s.CommunityId,
                    }
                ),
                IdempotencyKey = $"{code}:{r.Id:N}:{Guid.NewGuid():N}",
                CreatedBy = actor,
            }
        );
    }

    private void Audit(ResidentCommunityScope s, Guid actor, string action, object? before, object? after) =>
        repo.AddEvent(
            new ResidentAuditEvent
            {
                OrganizationId = s.OrganizationId,
                CommunityId = s.CommunityId,
                ResidentId = s.ResidentId,
                ActorUserId = actor,
                Action = action,
                BeforeValues = before is null ? null : JsonSerializer.Serialize(before),
                AfterValues = after is null ? null : JsonSerializer.Serialize(after),
                CreatedBy = actor,
            }
        );

    private static ResidentDto Map(ResidentCommunityScope s, bool contact) =>
        new(
            s.ResidentId,
            s.Resident.UserId,
            s.Resident.FirstName,
            s.Resident.LastName,
            contact ? s.Resident.Email : null,
            contact ? s.Resident.Phone : null,
            s.Resident.ResidentTypeId,
            s.Id,
            s.OrganizationId,
            s.CommunityId,
            s.ApprovalStatusCode,
            s.Resident.IsActive
        );

    private static AssignmentDto Map(ResidentUnitAssignment x) =>
        new(x.Id, x.ResidentId, x.UnitId, x.RelationshipTypeId, x.IsPrimaryContact, x.StartDate, x.EndDate, x.IsActive);
}
