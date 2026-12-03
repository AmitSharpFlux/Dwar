using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Auditing.Entities;
using Dwar.Resident.Api.Modules.Billing.Entities;
using Dwar.Resident.Api.Modules.Buildings.Entities;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Files.Entities;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Dwar.Resident.Api.Modules.Helpdesk.Entities;
using Dwar.Resident.Api.Modules.Notifications.Entities;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Dwar.Resident.Api.Modules.Units.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Infrastructure.Persistence;

public sealed class ResidentDbContext(DbContextOptions<ResidentDbContext> options) : DbContext(options)
{
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<ResidentialUnit> Units => Set<ResidentialUnit>();
    public DbSet<ResidentProfile> Residents => Set<ResidentProfile>();
    public DbSet<ResidentCommunityScope> ResidentCommunityScopes => Set<ResidentCommunityScope>();
    public DbSet<ResidentUnitAssignment> ResidentUnitAssignments => Set<ResidentUnitAssignment>();
    public DbSet<ResidentAuditEvent> ResidentAuditEvents => Set<ResidentAuditEvent>();
    public DbSet<InternalNotification> InternalNotifications => Set<InternalNotification>();
    public DbSet<IntegrationOutbox> IntegrationOutbox => Set<IntegrationOutbox>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<GateVisit> GateVisits => Set<GateVisit>();
    public DbSet<GatePass> GatePasses => Set<GatePass>();
    public DbSet<DailyHelp> DailyHelps => Set<DailyHelp>();
    public DbSet<DailyHelpUnit> DailyHelpUnits => Set<DailyHelpUnit>();
    public DbSet<DailyHelpAttendance> DailyHelpAttendance => Set<DailyHelpAttendance>();
    public DbSet<ResidentVehicle> ResidentVehicles => Set<ResidentVehicle>();
    public DbSet<GateAlert> GateAlerts => Set<GateAlert>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();
    public DbSet<HelpdeskTicket> HelpdeskTickets => Set<HelpdeskTicket>();
    public DbSet<HelpdeskUpdate> HelpdeskUpdates => Set<HelpdeskUpdate>();
    public DbSet<BillingSettings> BillingSettings => Set<BillingSettings>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillLine> BillLines => Set<BillLine>();
    public DbSet<BillPayment> BillPayments => Set<BillPayment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasPostgresExtension("pg_trgm");
        Base<Building>(b, "buildings");
        Base<ResidentialUnit>(b, "units");
        Base<ResidentProfile>(b, "residents");
        Base<ResidentCommunityScope>(b, "resident_community_scopes");
        Base<ResidentUnitAssignment>(b, "resident_unit_assignments");
        Base<ResidentAuditEvent>(b, "resident_audit_events");
        Base<InternalNotification>(b, "internal_notifications");
        Base<IntegrationOutbox>(b, "integration_outbox");
        b.Entity<Building>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(50);
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(200);
            e.HasIndex(x => new { x.CommunityId, x.Code }).IsUnique();
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.IsActive,
            });
            e.HasIndex(x => x.Name).HasMethod("gin").HasOperators("gin_trgm_ops");
        });
        b.Entity<ResidentialUnit>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.BuildingId).HasColumnName("building_id");
            e.Property(x => x.UnitNumber).HasColumnName("unit_number").HasMaxLength(30);
            e.Property(x => x.FloorNumber).HasColumnName("floor_number").HasMaxLength(20);
            e.Property(x => x.AreaSqFt).HasColumnName("area_sq_ft").HasPrecision(10, 2);
            e.Property(x => x.UnitTypeId).HasColumnName("unit_type_id");
            e.Property(x => x.OccupancyStatusId).HasColumnName("occupancy_status_id");
            e.HasOne(x => x.Building).WithMany().HasForeignKey(x => x.BuildingId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.IsActive,
            });
            e.HasIndex(x => x.BuildingId);
            e.HasIndex(x => new { x.BuildingId, x.UnitNumber }).IsUnique().HasFilter("building_id IS NOT NULL");
            e.HasIndex(x => new { x.CommunityId, x.UnitNumber }).IsUnique().HasFilter("building_id IS NULL");
            e.HasIndex(x => x.UnitNumber).HasMethod("gin").HasOperators("gin_trgm_ops");
        });
        b.Entity<ResidentProfile>(e =>
        {
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.FirstName).HasColumnName("first_name").HasMaxLength(100);
            e.Property(x => x.LastName).HasColumnName("last_name").HasMaxLength(100);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(320);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
            e.Property(x => x.ResidentTypeId).HasColumnName("resident_type_id");
            e.HasIndex(x => x.UserId).IsUnique().HasFilter("user_id IS NOT NULL AND is_active = true");
            e.HasIndex(x => new { x.LastName, x.FirstName });
        });
        b.Entity<ResidentCommunityScope>(e =>
        {
            e.Property(x => x.ResidentId).HasColumnName("resident_id");
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.ApprovalStatusId).HasColumnName("approval_status_id");
            e.Property(x => x.ApprovalStatusCode).HasColumnName("approval_status_code").HasMaxLength(30);
            e.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            e.Property(x => x.ApprovedAt).HasColumnName("approved_at");
            e.Property(x => x.ApprovedBy).HasColumnName("approved_by");
            e.Property(x => x.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(1000);
            e.HasOne(x => x.Resident).WithMany(x => x.Scopes).HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ResidentId, x.CommunityId }).IsUnique();
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.ApprovalStatusId,
                x.IsActive,
            });
        });
        b.Entity<ResidentUnitAssignment>(e =>
        {
            e.Property(x => x.ResidentScopeId).HasColumnName("resident_scope_id");
            e.Property(x => x.ResidentId).HasColumnName("resident_id");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.Property(x => x.RelationshipTypeId).HasColumnName("relationship_type_id");
            e.Property(x => x.IsPrimaryContact).HasColumnName("is_primary_contact");
            e.Property(x => x.StartDate).HasColumnName("start_date");
            e.Property(x => x.EndDate).HasColumnName("end_date");
            e.HasOne(x => x.ResidentScope)
                .WithMany(x => x.Assignments)
                .HasForeignKey(x => x.ResidentScopeId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ResidentProfile>().WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ResidentialUnit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new
            {
                x.ResidentId,
                x.UnitId,
                x.IsActive,
            });
            e.HasIndex(x => new { x.UnitId, x.IsActive });
            e.ToTable(t => t.HasCheckConstraint("ck_assignment_dates", "end_date IS NULL OR end_date >= start_date"));
        });
        ConfigureAudit(b);
        ConfigureNotifications(b);
        GateModel.Configure(b);
        ConfigureFiles(b);
        HelpdeskModel.Configure(b);
        BillingModel.Configure(b);
    }

    private static void ConfigureAudit(ModelBuilder b)
    {
        b.Entity<ResidentAuditEvent>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.ResidentId).HasColumnName("resident_id");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.Property(x => x.AssignmentId).HasColumnName("assignment_id");
            e.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(100);
            e.Property(x => x.BeforeValues).HasColumnName("before_values").HasColumnType("jsonb");
            e.Property(x => x.AfterValues).HasColumnName("after_values").HasColumnType("jsonb");
            e.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.OccurredAt,
            });
        });
    }

    private static void ConfigureNotifications(ModelBuilder b)
    {
        b.Entity<InternalNotification>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.RecipientUserId).HasColumnName("recipient_user_id");
            e.Property(x => x.EventCode).HasColumnName("event_code").HasMaxLength(100);
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(200);
            e.Property(x => x.Message).HasColumnName("message").HasMaxLength(2000);
            e.Property(x => x.RelatedEntityType).HasColumnName("related_entity_type").HasMaxLength(100);
            e.Property(x => x.RelatedEntityId).HasColumnName("related_entity_id");
            e.Property(x => x.ReadAt).HasColumnName("read_at");
            e.Property(x => x.TitleKey).HasColumnName("title_key").HasMaxLength(200);
            e.Property(x => x.MessageKey).HasColumnName("message_key").HasMaxLength(500);
            e.Property(x => x.MessageArgs).HasColumnName("message_args").HasColumnType("jsonb");
            e.Property(x => x.PushedAt).HasColumnName("pushed_at");
            e.Property(x => x.PushAttempts).HasColumnName("push_attempts").HasDefaultValue(0);
            e.HasIndex(x => new { x.PushedAt, x.CreatedAt })
                .HasFilter("pushed_at IS NULL")
                .HasDatabaseName("ix_internal_notifications_push_pending");
            e.HasIndex(x => new
            {
                x.RecipientUserId,
                x.IsActive,
                x.ReadAt,
            });
        });
        Base<DeviceToken>(b, "device_tokens");
        b.Entity<DeviceToken>(e =>
        {
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.Token).HasColumnName("token").HasMaxLength(512);
            e.Property(x => x.Platform).HasColumnName("platform").HasMaxLength(20);
            e.Property(x => x.Language).HasColumnName("language").HasMaxLength(10);
            e.Property(x => x.LastSeenAt).HasColumnName("last_seen_at");
            // A phone's token belongs to whoever signed in last on it.
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => new { x.UserId, x.IsActive });
        });
        b.Entity<IntegrationOutbox>(e =>
        {
            e.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(150);
            e.Property(x => x.AggregateType).HasColumnName("aggregate_type").HasMaxLength(100);
            e.Property(x => x.AggregateId).HasColumnName("aggregate_id");
            e.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb");
            e.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            e.Property(x => x.ProcessedAt).HasColumnName("processed_at");
            e.Property(x => x.AttemptCount).HasColumnName("attempt_count");
            e.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(2000);
            e.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(100);
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.HasIndex(x => new { x.ProcessedAt, x.AttemptCount });
        });
    }

    private static void ConfigureFiles(ModelBuilder b)
    {
        Base<StoredFile>(b, "stored_files");
        b.Entity<StoredFile>(e =>
        {
            e.Property(x => x.Purpose).HasColumnName("purpose").HasMaxLength(30);
            e.Property(x => x.OwnerId).HasColumnName("owner_id");
            e.Property(x => x.AttachedAt).HasColumnName("attached_at");
            e.Property(x => x.DocumentType).HasColumnName("document_type").HasMaxLength(30);
            e.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(200);
            e.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(100);
            e.Property(x => x.SizeBytes).HasColumnName("size_bytes");
            e.Property(x => x.StorageKey).HasColumnName("storage_key").HasMaxLength(300);
            e.HasIndex(x => x.StorageKey).IsUnique();
            e.HasIndex(x => new { x.OwnerId, x.Purpose, x.IsActive });
            e.HasIndex(x => new { x.CreatedBy, x.CreatedAt });
        });
        Base<EmailMessage>(b, "email_messages");
        b.Entity<EmailMessage>(e =>
        {
            e.Property(x => x.ToAddress).HasColumnName("to_address").HasMaxLength(320);
            e.Property(x => x.ToName).HasColumnName("to_name").HasMaxLength(200);
            e.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(300);
            e.Property(x => x.HtmlBody).HasColumnName("html_body");
            e.Property(x => x.TextBody).HasColumnName("text_body");
            e.Property(x => x.Template).HasColumnName("template").HasMaxLength(100);
            e.Property(x => x.SentAt).HasColumnName("sent_at");
            e.Property(x => x.Attempts).HasColumnName("attempts").HasDefaultValue(0);
            e.Property(x => x.NextAttemptAt).HasColumnName("next_attempt_at");
            e.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(2000);
            e.Property(x => x.AttachmentFileIds).HasColumnName("attachment_file_ids").HasMaxLength(400);
            e.HasIndex(x => new { x.SentAt, x.NextAttemptAt }).HasFilter("sent_at IS NULL").HasDatabaseName("ix_email_messages_pending");
        });
    }

    internal static void Base<T>(ModelBuilder b, string table)
        where T : AuditableEntity
    {
        var e = b.Entity<T>();
        e.ToTable(table);
        e.HasKey(x => x.Id).HasName($"pk_{table}");
        e.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        e.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        e.Property(x => x.CreatedBy).HasColumnName("created_by");
        e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        e.Property(x => x.UpdatedBy).HasColumnName("updated_by");
        e.HasIndex(x => x.IsActive).HasDatabaseName($"idx_{table}_active");
    }
}
