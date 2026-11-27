using Dwar.Resident.Api.Common;

namespace Dwar.Resident.Api.Modules.Auditing.Entities;

public sealed class ResidentAuditEvent : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid? ResidentId { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? AssignmentId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? BeforeValues { get; set; }
    public string? AfterValues { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
