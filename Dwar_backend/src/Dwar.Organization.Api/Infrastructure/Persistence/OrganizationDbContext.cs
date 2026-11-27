using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Modules.Communities.Entities;
using Dwar.Organization.Api.Modules.Memberships.Entities;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Infrastructure.Persistence;

public sealed class OrganizationDbContext(DbContextOptions<OrganizationDbContext> options) : DbContext(options)
{
    public DbSet<OrganizationRecord> Organizations => Set<OrganizationRecord>();
    public DbSet<OrganizationMembership> OrganizationMemberships => Set<OrganizationMembership>();
    public DbSet<Community> Communities => Set<Community>();
    public DbSet<MembershipStatus> MembershipStatuses => Set<MembershipStatus>();
    public DbSet<CommunityMembership> CommunityMemberships => Set<CommunityMembership>();
    public DbSet<MembershipInvitation> MembershipInvitations => Set<MembershipInvitation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");
        ConfigureBase<OrganizationRecord>(modelBuilder, "organizations");
        ConfigureBase<OrganizationMembership>(modelBuilder, "organization_memberships");
        ConfigureBase<Community>(modelBuilder, "communities");
        ConfigureBase<MembershipStatus>(modelBuilder, "membership_statuses");
        ConfigureBase<CommunityMembership>(modelBuilder, "community_memberships");
        ConfigureBase<MembershipInvitation>(modelBuilder, "membership_invitations");
        modelBuilder.Entity<OrganizationRecord>(entity =>
        {
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000);
            entity.HasIndex(x => x.Code, "ux_organizations_code").IsUnique();
            entity.HasIndex(x => x.Code, "idx_organizations_code_trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
            entity.HasIndex(x => x.Name).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("idx_organizations_name_trgm");
        });
        modelBuilder.Entity<Community>(entity =>
        {
            entity.Property(x => x.OrganizationId).HasColumnName("organization_id").IsRequired();
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000);
            entity
                .HasOne(x => x.Organization)
                .WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_communities_organizations");
            entity.HasIndex(x => new { x.OrganizationId, x.Code }, "ux_communities_organization_code").IsUnique();
            entity.HasIndex(x => new { x.OrganizationId, x.IsActive }).HasDatabaseName("idx_communities_organization_active");
            entity.HasIndex(x => x.Code, "idx_communities_code_trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
            entity.HasIndex(x => x.Name).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("idx_communities_name_trgm");
        });
        modelBuilder.Entity<MembershipStatus>(entity =>
        {
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(30).IsRequired();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_membership_statuses_code");
        });
        modelBuilder.Entity<OrganizationMembership>(entity =>
        {
            entity.Property(x => x.OrganizationId).HasColumnName("organization_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.RoleId).HasColumnName("role_id");
            entity.Property(x => x.StatusId).HasColumnName("status_id");
            entity
                .HasOne(x => x.Status)
                .WithMany()
                .HasForeignKey(x => x.StatusId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_organization_memberships_statuses");
            entity
                .HasOne(x => x.Organization)
                .WithMany(x => x.Memberships)
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_organization_memberships_organizations");
            entity
                .HasIndex(x => new { x.OrganizationId, x.UserId })
                .IsUnique()
                .HasDatabaseName("ux_organization_memberships_organization_user");
            entity
                .HasIndex(x => new
                {
                    x.UserId,
                    x.StatusId,
                    x.IsActive,
                })
                .HasDatabaseName("idx_organization_memberships_user_status_active");
        });
        modelBuilder.Entity<CommunityMembership>(entity =>
        {
            entity.Property(x => x.CommunityId).HasColumnName("community_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.RoleId).HasColumnName("role_id");
            entity.Property(x => x.StatusId).HasColumnName("status_id");
            entity.HasOne(x => x.Community).WithMany().HasForeignKey(x => x.CommunityId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Status).WithMany().HasForeignKey(x => x.StatusId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.CommunityId, x.UserId }).IsUnique();
            entity.HasIndex(x => new
            {
                x.UserId,
                x.StatusId,
                x.IsActive,
            });
        });
        modelBuilder.Entity<MembershipInvitation>(entity =>
        {
            entity.Property(x => x.OrganizationId).HasColumnName("organization_id");
            entity.Property(x => x.CommunityId).HasColumnName("community_id");
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(320);
            entity.Property(x => x.RoleId).HasColumnName("role_id");
            entity.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(128);
            entity.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            entity.Property(x => x.AcceptedAt).HasColumnName("accepted_at");
            entity
                .HasOne<OrganizationRecord>()
                .WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_membership_invitations_organizations");
            entity
                .HasOne<Community>()
                .WithMany()
                .HasForeignKey(x => x.CommunityId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_membership_invitations_communities");
            entity.HasIndex(x => x.OrganizationId).HasDatabaseName("idx_membership_invitations_organization");
            entity.HasIndex(x => x.CommunityId).HasDatabaseName("idx_membership_invitations_community");
            entity.HasIndex(x => x.TokenHash).IsUnique();
        });
        SeedMembershipStatuses(modelBuilder);
    }

    private static void SeedMembershipStatuses(ModelBuilder modelBuilder)
    {
        var at = new DateTimeOffset(2026, 10, 15, 0, 0, 0, TimeSpan.Zero);
        modelBuilder
            .Entity<MembershipStatus>()
            .HasData(
                new MembershipStatus
                {
                    Id = Guid.Parse("40000000-0000-0000-0000-000000000001"),
                    Code = "PENDING",
                    Name = "Pending",
                    IsActive = true,
                    CreatedAt = at,
                },
                new MembershipStatus
                {
                    Id = Guid.Parse("40000000-0000-0000-0000-000000000002"),
                    Code = "ACTIVE",
                    Name = "Active",
                    IsActive = true,
                    CreatedAt = at,
                },
                new MembershipStatus
                {
                    Id = Guid.Parse("40000000-0000-0000-0000-000000000003"),
                    Code = "SUSPENDED",
                    Name = "Suspended",
                    IsActive = true,
                    CreatedAt = at,
                },
                new MembershipStatus
                {
                    Id = Guid.Parse("40000000-0000-0000-0000-000000000004"),
                    Code = "REVOKED",
                    Name = "Revoked",
                    IsActive = true,
                    CreatedAt = at,
                }
            );
    }

    private static void ConfigureBase<TEntity>(ModelBuilder modelBuilder, string tableName)
        where TEntity : AuditableEntity
    {
        var entity = modelBuilder.Entity<TEntity>();
        entity.ToTable(tableName);
        entity.HasKey(x => x.Id).HasName($"pk_{tableName}");
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()").IsRequired();
        entity.Property(x => x.CreatedBy).HasColumnName("created_by");
        entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        entity.Property(x => x.UpdatedBy).HasColumnName("updated_by");
        entity.HasIndex(x => x.IsActive).HasDatabaseName($"idx_{tableName}_active");
    }
}
