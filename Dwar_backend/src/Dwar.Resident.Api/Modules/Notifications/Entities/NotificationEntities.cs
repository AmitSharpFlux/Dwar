using Dwar.Resident.Api.Common;

namespace Dwar.Resident.Api.Modules.Notifications.Entities;

public sealed class InternalNotification : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid? RecipientUserId { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string RelatedEntityType { get; set; } = string.Empty;
    public Guid RelatedEntityId { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

public sealed class IntegrationOutbox : AuditableEntity
{
    public string EventType { get; set; } = string.Empty;
    public string AggregateType { get; set; } = string.Empty;
    public Guid AggregateId { get; set; }
    public string Payload { get; set; } = "{}";
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAt { get; set; }
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
}
