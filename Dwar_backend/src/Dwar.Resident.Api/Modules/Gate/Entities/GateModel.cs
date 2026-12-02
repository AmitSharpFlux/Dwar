using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Units.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Gate.Entities;

/// <summary>Table and column mapping for the gate module (snake_case, like the rest of the Resident database).</summary>
internal static class GateModel
{
    public static void Configure(ModelBuilder b)
    {
        ResidentDbContext.Base<GateVisit>(b, "gate_visits");
        ResidentDbContext.Base<GatePass>(b, "gate_passes");
        ResidentDbContext.Base<DailyHelp>(b, "daily_help");
        ResidentDbContext.Base<DailyHelpUnit>(b, "daily_help_units");
        ResidentDbContext.Base<DailyHelpAttendance>(b, "daily_help_attendance");
        ResidentDbContext.Base<ResidentVehicle>(b, "resident_vehicles");
        ResidentDbContext.Base<GateAlert>(b, "gate_alerts");

        b.Entity<GateVisit>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.Property(x => x.VisitorType).HasColumnName("visitor_type").HasMaxLength(30);
            e.Property(x => x.VisitorName).HasColumnName("visitor_name").HasMaxLength(100);
            e.Property(x => x.VisitorPhone).HasColumnName("visitor_phone").HasMaxLength(16);
            e.Property(x => x.Company).HasColumnName("company").HasMaxLength(100);
            e.Property(x => x.VehicleNumber).HasColumnName("vehicle_number").HasMaxLength(20);
            e.Property(x => x.GuestCount).HasColumnName("guest_count");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(30);
            e.Property(x => x.Source).HasColumnName("source").HasMaxLength(20);
            e.Property(x => x.PassId).HasColumnName("pass_id");
            e.Property(x => x.RequestedAt).HasColumnName("requested_at");
            e.Property(x => x.DecidedAt).HasColumnName("decided_at");
            e.Property(x => x.DecidedBy).HasColumnName("decided_by");
            e.Property(x => x.DecisionNote).HasColumnName("decision_note").HasMaxLength(500);
            e.Property(x => x.CheckedInAt).HasColumnName("checked_in_at");
            e.Property(x => x.CheckedInBy).HasColumnName("checked_in_by");
            e.Property(x => x.CheckedOutAt).HasColumnName("checked_out_at");
            e.Property(x => x.CheckedOutBy).HasColumnName("checked_out_by");
            e.Property(x => x.CollectionCode).HasColumnName("collection_code").HasMaxLength(6);
            e.Property(x => x.CollectedAt).HasColumnName("collected_at");
            e.Property(x => x.CollectedBy).HasColumnName("collected_by");
            e.Property(x => x.GateNote).HasColumnName("gate_note").HasMaxLength(500);
            e.Property(x => x.PhotoFileId).HasColumnName("photo_file_id");
            e.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
            e.HasOne<ResidentialUnit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.Status,
                x.RequestedAt,
            });
            e.HasIndex(x => new { x.UnitId, x.RequestedAt });
            e.HasIndex(x => new { x.CommunityId, x.CollectionCode }).HasFilter("collection_code IS NOT NULL");
            e.ToTable(t => t.HasCheckConstraint("ck_gate_visits_guest_count", "guest_count BETWEEN 1 AND 50"));
        });

        b.Entity<GatePass>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.Property(x => x.VisitorType).HasColumnName("visitor_type").HasMaxLength(30);
            e.Property(x => x.VisitorName).HasColumnName("visitor_name").HasMaxLength(100);
            e.Property(x => x.VisitorPhone).HasColumnName("visitor_phone").HasMaxLength(16);
            e.Property(x => x.Company).HasColumnName("company").HasMaxLength(100);
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(6);
            e.Property(x => x.ValidFrom).HasColumnName("valid_from");
            e.Property(x => x.ValidUntil).HasColumnName("valid_until");
            e.Property(x => x.MaxEntries).HasColumnName("max_entries");
            e.Property(x => x.UsedEntries).HasColumnName("used_entries");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(30);
            e.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
            e.HasOne<ResidentialUnit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new
            {
                x.CommunityId,
                x.Code,
                x.Status,
            });
            e.HasIndex(x => new { x.UnitId, x.ValidFrom });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_gate_passes_dates", "valid_until > valid_from");
                t.HasCheckConstraint("ck_gate_passes_entries", "max_entries >= 1 AND used_entries >= 0 AND used_entries <= max_entries");
            });
        });

        b.Entity<DailyHelp>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(16);
            e.Property(x => x.Category).HasColumnName("category").HasMaxLength(30);
            e.Property(x => x.Passcode).HasColumnName("passcode").HasMaxLength(6);
            e.Property(x => x.PhotoFileId).HasColumnName("photo_file_id");
            e.HasIndex(x => new { x.CommunityId, x.Passcode }).IsUnique().HasFilter("is_active = true");
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.IsActive,
            });
        });

        b.Entity<DailyHelpUnit>(e =>
        {
            e.Property(x => x.DailyHelpId).HasColumnName("daily_help_id");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.HasOne(x => x.DailyHelp).WithMany(x => x.Units).HasForeignKey(x => x.DailyHelpId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ResidentialUnit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DailyHelpId, x.UnitId }).IsUnique();
            e.HasIndex(x => new { x.UnitId, x.IsActive });
        });

        b.Entity<DailyHelpAttendance>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.DailyHelpId).HasColumnName("daily_help_id");
            e.Property(x => x.CheckedInAt).HasColumnName("checked_in_at");
            e.Property(x => x.CheckedInBy).HasColumnName("checked_in_by");
            e.Property(x => x.CheckedOutAt).HasColumnName("checked_out_at");
            e.Property(x => x.CheckedOutBy).HasColumnName("checked_out_by");
            e.HasOne<DailyHelp>().WithMany().HasForeignKey(x => x.DailyHelpId).OnDelete(DeleteBehavior.Restrict);
            // At most one open visit per person: the database rejects a second check-in without a check-out.
            e.HasIndex(x => x.DailyHelpId)
                .IsUnique()
                .HasFilter("checked_out_at IS NULL AND is_active = true")
                .HasDatabaseName("ux_daily_help_attendance_open");
            e.HasIndex(x => new { x.CommunityId, x.CheckedInAt });
            e.ToTable(t =>
                t.HasCheckConstraint("ck_daily_help_attendance_times", "checked_out_at IS NULL OR checked_out_at >= checked_in_at")
            );
        });

        b.Entity<ResidentVehicle>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.Property(x => x.RegistrationNumber).HasColumnName("registration_number").HasMaxLength(20);
            e.Property(x => x.VehicleType).HasColumnName("vehicle_type").HasMaxLength(20);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(100);
            e.HasOne<ResidentialUnit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CommunityId, x.RegistrationNumber }).IsUnique().HasFilter("is_active = true");
            e.HasIndex(x => new { x.UnitId, x.IsActive });
        });

        b.Entity<GateAlert>(e =>
        {
            e.Property(x => x.OrganizationId).HasColumnName("organization_id");
            e.Property(x => x.CommunityId).HasColumnName("community_id");
            e.Property(x => x.UnitId).HasColumnName("unit_id");
            e.Property(x => x.AlertType).HasColumnName("alert_type").HasMaxLength(30);
            e.Property(x => x.Message).HasColumnName("message").HasMaxLength(500);
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(30);
            e.Property(x => x.RaisedAt).HasColumnName("raised_at");
            e.Property(x => x.AcknowledgedAt).HasColumnName("acknowledged_at");
            e.Property(x => x.AcknowledgedBy).HasColumnName("acknowledged_by");
            e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
            e.Property(x => x.ResolvedBy).HasColumnName("resolved_by");
            e.HasOne<ResidentialUnit>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new
            {
                x.OrganizationId,
                x.CommunityId,
                x.Status,
                x.RaisedAt,
            });
        });
    }
}
