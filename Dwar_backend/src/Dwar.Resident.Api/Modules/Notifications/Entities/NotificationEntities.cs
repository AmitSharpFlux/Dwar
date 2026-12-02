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

    /// <summary>English title/message templates (keys into notification-texts.json) and their {{arguments}}, so each
    /// device gets the text in its own language. Title/Message above hold the English rendering.</summary>
    public string? TitleKey { get; set; }
    public string? MessageKey { get; set; }
    public string? MessageArgs { get; set; }

    /// <summary>When push delivery finished (sent, or nothing to send). Null = waiting for the push worker.</summary>
    public DateTimeOffset? PushedAt { get; set; }
    public int PushAttempts { get; set; }
}

/// <summary>A phone that receives push notifications for a user, with the language chosen in the app.</summary>
public sealed class DeviceToken : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public string Platform { get; set; } = "android";
    public string Language { get; set; } = "en";
    public DateTimeOffset LastSeenAt { get; set; }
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
