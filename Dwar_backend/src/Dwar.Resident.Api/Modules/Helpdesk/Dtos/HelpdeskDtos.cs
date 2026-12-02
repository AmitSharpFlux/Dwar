using System.ComponentModel.DataAnnotations;

namespace Dwar.Resident.Api.Modules.Helpdesk.Dtos;

public sealed record TicketDto(
    Guid Id,
    int Number,
    Guid OrganizationId,
    Guid CommunityId,
    Guid? UnitId,
    string UnitLabel,
    bool IsCommonArea,
    string Category,
    string Title,
    string Priority,
    string Status,
    string RaisedByName,
    Guid? AssignedTo,
    string? AssignedToName,
    DateTimeOffset CreatedAt,
    DateTimeOffset DueAt,
    bool Overdue,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset? ClosedAt,
    int ReopenCount,
    int? Rating,
    string? RatingComment,
    DateTimeOffset LastActivityAt
);

public sealed record AttachmentDto(Guid Id, string FileName, string ContentType, long SizeBytes, string Url);

public sealed record TicketUpdateDto(
    Guid Id,
    string Kind,
    string AuthorName,
    bool ByStaff,
    string? Body,
    string? FromValue,
    string? ToValue,
    bool IsInternal,
    DateTimeOffset CreatedAt,
    IReadOnlyCollection<AttachmentDto> Attachments
);

/// <summary>What the signed-in user may do with the ticket now (buttons in the apps).</summary>
public sealed record TicketActionsDto(
    bool CanComment,
    bool CanAddInternalNote,
    bool CanAssign,
    bool CanChangePriority,
    IReadOnlyCollection<string> NextStatuses,
    bool CanCancel,
    bool CanConfirm,
    bool CanReopen,
    bool CanRate
);

public sealed record TicketDetailDto(
    TicketDto Ticket,
    string Description,
    IReadOnlyCollection<AttachmentDto> Attachments,
    IReadOnlyCollection<TicketUpdateDto> Updates,
    TicketActionsDto Actions
);

public sealed record HelpdeskSummaryDto(
    int Open,
    int InProgress,
    int OnHold,
    int Overdue,
    int Unassigned,
    int ResolvedLast30Days,
    double? AverageRating,
    double? AverageResolutionHours
);

public sealed record StaffMemberDto(Guid UserId, string Label);

public sealed record HelpdeskOptionsDto(IReadOnlyCollection<string> Categories, IReadOnlyCollection<string> Priorities, IReadOnlyCollection<string> Statuses);

public abstract class HelpdeskScopedRequest
{
    [Required]
    public Guid? OrganizationId { get; set; }

    [Required]
    public Guid? CommunityId { get; set; }
}

public sealed class StaffTicketRequest : HelpdeskScopedRequest
{
    /// <summary>The flat; leave empty with <see cref="IsCommonArea"/> for lifts, gardens, corridors…</summary>
    public Guid? UnitId { get; set; }

    public bool IsCommonArea { get; set; }

    [Required, StringLength(30)]
    public string Category { get; set; } = "OTHER";

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 3)]
    public string Description { get; set; } = string.Empty;

    [StringLength(10)]
    public string Priority { get; set; } = "NORMAL";

    [MaxLength(5)]
    public List<Guid> AttachmentFileIds { get; set; } = [];
}

public sealed class MyTicketRequest
{
    [Required]
    public Guid? UnitId { get; set; }

    /// <summary>A problem outside the flat (lift, garden, parking…); the flat only says who raised it.</summary>
    public bool IsCommonArea { get; set; }

    [Required, StringLength(30)]
    public string Category { get; set; } = "OTHER";

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 3)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Residents mark a ticket urgent (water leak, no power); otherwise it is NORMAL.</summary>
    public bool Urgent { get; set; }

    [MaxLength(5)]
    public List<Guid> AttachmentFileIds { get; set; } = [];
}

public sealed class CommentRequest
{
    [Required, StringLength(2000, MinimumLength = 1)]
    public string Body { get; set; } = string.Empty;

    [MaxLength(5)]
    public List<Guid> AttachmentFileIds { get; set; } = [];
}

public sealed class StaffCommentRequest : HelpdeskScopedRequest
{
    [Required, StringLength(2000, MinimumLength = 1)]
    public string Body { get; set; } = string.Empty;

    /// <summary>Staff-only note, not shown to residents.</summary>
    public bool Internal { get; set; }

    [MaxLength(5)]
    public List<Guid> AttachmentFileIds { get; set; } = [];
}

public sealed class AssignRequest : HelpdeskScopedRequest
{
    /// <summary>Null to unassign.</summary>
    public Guid? AssigneeUserId { get; set; }
}

public sealed class StatusRequest : HelpdeskScopedRequest
{
    [Required, StringLength(20)]
    public string Status { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Note { get; set; }
}

public sealed class PriorityRequest : HelpdeskScopedRequest
{
    [Required, StringLength(10)]
    public string Priority { get; set; } = "NORMAL";
}

public sealed class ReasonRequest
{
    [Required, StringLength(2000, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}

public sealed class RatingRequest
{
    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }
}

public sealed class TicketFilter
{
    [StringLength(20)]
    public string? Status { get; set; }

    [StringLength(30)]
    public string? Category { get; set; }

    [StringLength(10)]
    public string? Priority { get; set; }

    /// <summary>"me", "unassigned" or a user id.</summary>
    [StringLength(40)]
    public string? Assigned { get; set; }

    public bool OverdueOnly { get; set; }

    /// <summary>Ticket number, title or flat.</summary>
    [StringLength(100)]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
