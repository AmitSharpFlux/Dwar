using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Helpdesk.Entities;

public static class TicketStatuses
{
    public const string Open = "OPEN";
    public const string InProgress = "IN_PROGRESS";
    public const string OnHold = "ON_HOLD";
    public const string Resolved = "RESOLVED";
    public const string Closed = "CLOSED";
    public const string Cancelled = "CANCELLED";

    public static readonly HashSet<string> All = [Open, InProgress, OnHold, Resolved, Closed, Cancelled];

    /// <summary>Still being worked on: counts as open and can be overdue.</summary>
    public static readonly HashSet<string> Active = [Open, InProgress, OnHold];
}

public static class TicketPriorities
{
    public const string Low = "LOW";
    public const string Normal = "NORMAL";
    public const string High = "HIGH";
    public const string Urgent = "URGENT";

    public static readonly string[] All = [Low, Normal, High, Urgent];

    /// <summary>Target time to resolve a ticket, from when it is raised (or reopened).</summary>
    public static TimeSpan Target(string priority) =>
        priority switch
        {
            Urgent => TimeSpan.FromHours(4),
            High => TimeSpan.FromHours(24),
            Low => TimeSpan.FromDays(7),
            _ => TimeSpan.FromDays(3),
        };
}

public static class TicketCategories
{
    public static readonly string[] All =
    [
        "PLUMBING",
        "ELECTRICAL",
        "CARPENTRY",
        "LIFT",
        "WATER_SUPPLY",
        "CLEANING",
        "PEST_CONTROL",
        "SECURITY",
        "PARKING",
        "NOISE",
        "COMMON_AREA",
        "OTHER",
    ];
}

/// <summary>What a timeline entry records.</summary>
public static class UpdateKinds
{
    public const string Created = "CREATED";
    public const string Comment = "COMMENT";
    public const string Status = "STATUS";
    public const string Assigned = "ASSIGNED";
    public const string Priority = "PRIORITY";
    public const string Rated = "RATED";
}

/// <summary>A complaint or service request for a flat or a common area of a community.</summary>
public sealed class HelpdeskTicket : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }

    /// <summary>Per-community running number shown to people ("#12").</summary>
    public int Number { get; set; }

    /// <summary>The flat; null for a common-area ticket raised by staff.</summary>
    public Guid? UnitId { get; set; }

    public bool IsCommonArea { get; set; }
    public string Category { get; set; } = "OTHER";
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = TicketPriorities.Normal;
    public string Status { get; set; } = TicketStatuses.Open;
    public Guid RaisedBy { get; set; }
    public string RaisedByName { get; set; } = string.Empty;
    public Guid? AssignedTo { get; set; }
    public string? AssignedToName { get; set; }
    public DateTimeOffset? AssignedAt { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public int ReopenCount { get; set; }
    public int? Rating { get; set; }
    public string? RatingComment { get; set; }
    public DateTimeOffset LastActivityAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

/// <summary>A timeline entry: reply, internal note, status/assignment/priority change or rating. Attachments are stored files owned by the entry.</summary>
public sealed class HelpdeskUpdate : AuditableEntity
{
    public Guid TicketId { get; set; }
    public string Kind { get; set; } = UpdateKinds.Comment;

    /// <summary>Null for automatic changes (e.g. auto-close).</summary>
    public Guid? AuthorUserId { get; set; }

    public string AuthorName { get; set; } = string.Empty;
    public bool ByStaff { get; set; }
    public string? Body { get; set; }
    public string? FromValue { get; set; }
    public string? ToValue { get; set; }

    /// <summary>Staff-only note, never shown to residents.</summary>
    public bool IsInternal { get; set; }
}

internal static class HelpdeskModel
{
    public static void Configure(ModelBuilder b)
    {
        ResidentDbContext.Base<HelpdeskTicket>(b, "helpdesk_tickets");
        ResidentDbContext.Base<HelpdeskUpdate>(b, "helpdesk_updates");
        b.Entity<HelpdeskTicket>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.Number).HasColumnName("number");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.Property(x => x.IsCommonArea).HasColumnName("is_common_area");
            e.Property(x => x.Category).HasColumnName("category").HasMaxLength(30);
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(150);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
            e.Property(x => x.Priority).HasColumnName("priority").HasMaxLength(10);
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20);
            e.Property(x => x.RaisedBy).HasColumnName("raised_by");
            e.Property(x => x.RaisedByName).HasColumnName("raised_by_name").HasMaxLength(200);
            e.Property(x => x.AssignedTo).HasColumnName("assigned_to");
            e.Property(x => x.AssignedToName).HasColumnName("assigned_to_name").HasMaxLength(320);
            e.Property(x => x.AssignedAt).HasColumnName("assigned_at");
            e.Property(x => x.DueAt).HasColumnName("due_at");
            e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
            e.Property(x => x.ClosedAt).HasColumnName("closed_at");
            e.Property(x => x.ReopenCount).HasColumnName("reopen_count");
            e.Property(x => x.Rating).HasColumnName("rating");
            e.Property(x => x.RatingComment).HasColumnName("rating_comment").HasMaxLength(500);
            e.Property(x => x.LastActivityAt).HasColumnName("last_activity_at");
            e.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
            e.HasIndex(x => new { x.CommunityId, x.Number }).IsUnique();
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.Status,
                x.LastActivityAt,
            });
            e.HasIndex(x => new { x.UnitId, x.Status });
            e.HasIndex(x => new { x.AssignedTo, x.Status });
            e.HasIndex(x => new { x.Status, x.ResolvedAt });
            e.ToTable(t => t.HasCheckConstraint("ck_helpdesk_tickets_rating", "rating IS NULL OR rating BETWEEN 1 AND 5"));
        });
        b.Entity<HelpdeskUpdate>(e =>
        {
            e.Property(x => x.TicketId).HasColumnName("ticket_id");
            e.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(20);
            e.Property(x => x.AuthorUserId).HasColumnName("author_user_id");
            e.Property(x => x.AuthorName).HasColumnName("author_name").HasMaxLength(320);
            e.Property(x => x.ByStaff).HasColumnName("by_staff");
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(2000);
            e.Property(x => x.FromValue).HasColumnName("from_value").HasMaxLength(50);
            e.Property(x => x.ToValue).HasColumnName("to_value").HasMaxLength(50);
            e.Property(x => x.IsInternal).HasColumnName("is_internal");
            e.HasOne<HelpdeskTicket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.TicketId, x.CreatedAt });
        });
    }
}
