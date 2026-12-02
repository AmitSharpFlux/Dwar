using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Common.Authorization;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Dwar.Identity.Api.Modules.Email;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Infrastructure.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureBase<User>(modelBuilder, "users");
        ConfigureBase<Role>(modelBuilder, "roles");
        ConfigureBase<Permission>(modelBuilder, "permissions");
        ConfigureBase<RolePermission>(modelBuilder, "role_permissions");
        ConfigureBase<UserRole>(modelBuilder, "user_roles");
        ConfigureBase<PasswordResetToken>(modelBuilder, "password_reset_tokens");
        ConfigureBase<EmailMessage>(modelBuilder, "email_messages");
        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
            entity.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            entity.Property(x => x.UsedAt).HasColumnName("used_at");
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<EmailMessage>(entity =>
        {
            entity.Property(x => x.ToAddress).HasColumnName("to_address").HasMaxLength(320).IsRequired();
            entity.Property(x => x.ToName).HasColumnName("to_name").HasMaxLength(200);
            entity.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(300).IsRequired();
            entity.Property(x => x.HtmlBody).HasColumnName("html_body").IsRequired();
            entity.Property(x => x.TextBody).HasColumnName("text_body").IsRequired();
            entity.Property(x => x.Template).HasColumnName("template").HasMaxLength(100).IsRequired();
            entity.Property(x => x.SentAt).HasColumnName("sent_at");
            entity.Property(x => x.Attempts).HasColumnName("attempts").HasDefaultValue(0);
            entity.Property(x => x.NextAttemptAt).HasColumnName("next_attempt_at");
            entity.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(2000);
            entity.HasIndex(x => new { x.SentAt, x.NextAttemptAt }).HasFilter("sent_at IS NULL").HasDatabaseName("ix_email_messages_pending");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(320).IsRequired();
            entity.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
        });
        modelBuilder.Entity<Role>(entity =>
        {
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(150).IsRequired();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
        });
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.Property(x => x.RoleId).HasColumnName("role_id");
            entity.Property(x => x.PermissionId).HasColumnName("permission_id");
            entity.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
            entity.HasIndex(x => x.RoleId);
            entity.HasIndex(x => x.PermissionId);
            entity.HasOne(x => x.Role).WithMany(x => x.RolePermissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity
                .HasOne(x => x.Permission)
                .WithMany(x => x.RolePermissions)
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.RoleId).HasColumnName("role_id");
            entity.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.RoleId);
            entity.HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Role).WithMany(x => x.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        SeedAuthData(modelBuilder);
    }

    private static void SeedAuthData(ModelBuilder modelBuilder)
    {
        var adminRoleId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var userRoleId = Guid.Parse("10000000-0000-0000-0000-000000000002");
        var usersCreateId = Guid.Parse("20000000-0000-0000-0000-000000000001");
        var usersViewId = Guid.Parse("20000000-0000-0000-0000-000000000002");
        var usersUpdateId = Guid.Parse("20000000-0000-0000-0000-000000000003");
        var usersDeactivateId = Guid.Parse("20000000-0000-0000-0000-000000000004");
        var departmentsViewId = Guid.Parse("20000000-0000-0000-0000-000000000005");
        var departmentsCreateId = Guid.Parse("20000000-0000-0000-0000-000000000006");
        var departmentsUpdateId = Guid.Parse("20000000-0000-0000-0000-000000000007");
        var departmentsDeactivateId = Guid.Parse("20000000-0000-0000-0000-000000000008");
        var lookupTypesViewId = Guid.Parse("20000000-0000-0000-0000-000000000009");
        var lookupTypesCreateId = Guid.Parse("20000000-0000-0000-0000-000000000010");
        var lookupTypesUpdateId = Guid.Parse("20000000-0000-0000-0000-000000000011");
        var lookupTypesDeactivateId = Guid.Parse("20000000-0000-0000-0000-000000000012");
        var lookupValuesViewId = Guid.Parse("20000000-0000-0000-0000-000000000013");
        var lookupValuesCreateId = Guid.Parse("20000000-0000-0000-0000-000000000014");
        var lookupValuesUpdateId = Guid.Parse("20000000-0000-0000-0000-000000000015");
        var lookupValuesDeactivateId = Guid.Parse("20000000-0000-0000-0000-000000000016");
        var organizationsViewId = Guid.Parse("20000000-0000-0000-0000-000000000017");
        var organizationsCreateId = Guid.Parse("20000000-0000-0000-0000-000000000018");
        var organizationsUpdateId = Guid.Parse("20000000-0000-0000-0000-000000000019");
        var organizationsDeactivateId = Guid.Parse("20000000-0000-0000-0000-000000000020");
        var communitiesViewId = Guid.Parse("20000000-0000-0000-0000-000000000021");
        var communitiesCreateId = Guid.Parse("20000000-0000-0000-0000-000000000022");
        var communitiesUpdateId = Guid.Parse("20000000-0000-0000-0000-000000000023");
        var communitiesDeactivateId = Guid.Parse("20000000-0000-0000-0000-000000000024");
        var createdAt = new DateTimeOffset(2026, 9, 22, 0, 0, 0, TimeSpan.Zero);

        modelBuilder
            .Entity<Role>()
            .HasData(
                new Role
                {
                    Id = adminRoleId,
                    Name = "Admin",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Role
                {
                    Id = userRoleId,
                    Name = "User",
                    IsActive = true,
                    CreatedAt = createdAt,
                }
            );

        modelBuilder
            .Entity<Permission>()
            .HasData(
                new Permission
                {
                    Id = usersCreateId,
                    Code = "USERS_CREATE",
                    Name = "Create Users",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = usersViewId,
                    Code = "USERS_VIEW",
                    Name = "View Users",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = usersUpdateId,
                    Code = "USERS_UPDATE",
                    Name = "Update Users",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = usersDeactivateId,
                    Code = "USERS_DEACTIVATE",
                    Name = "Deactivate Users",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = departmentsViewId,
                    Code = PermissionCodes.DepartmentsView,
                    Name = "View Departments",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = departmentsCreateId,
                    Code = PermissionCodes.DepartmentsCreate,
                    Name = "Create Departments",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = departmentsUpdateId,
                    Code = PermissionCodes.DepartmentsUpdate,
                    Name = "Update Departments",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = departmentsDeactivateId,
                    Code = PermissionCodes.DepartmentsDeactivate,
                    Name = "Deactivate Departments",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupTypesViewId,
                    Code = PermissionCodes.LookupTypesView,
                    Name = "View Lookup Types",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupTypesCreateId,
                    Code = PermissionCodes.LookupTypesCreate,
                    Name = "Create Lookup Types",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupTypesUpdateId,
                    Code = PermissionCodes.LookupTypesUpdate,
                    Name = "Update Lookup Types",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupTypesDeactivateId,
                    Code = PermissionCodes.LookupTypesDeactivate,
                    Name = "Deactivate Lookup Types",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupValuesViewId,
                    Code = PermissionCodes.LookupValuesView,
                    Name = "View Lookup Values",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupValuesCreateId,
                    Code = PermissionCodes.LookupValuesCreate,
                    Name = "Create Lookup Values",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupValuesUpdateId,
                    Code = PermissionCodes.LookupValuesUpdate,
                    Name = "Update Lookup Values",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = lookupValuesDeactivateId,
                    Code = PermissionCodes.LookupValuesDeactivate,
                    Name = "Deactivate Lookup Values",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = organizationsViewId,
                    Code = PermissionCodes.OrganizationsView,
                    Name = "View Organizations",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = organizationsCreateId,
                    Code = PermissionCodes.OrganizationsCreate,
                    Name = "Create Organizations",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = organizationsUpdateId,
                    Code = PermissionCodes.OrganizationsUpdate,
                    Name = "Update Organizations",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = organizationsDeactivateId,
                    Code = PermissionCodes.OrganizationsDeactivate,
                    Name = "Deactivate Organizations",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = communitiesViewId,
                    Code = PermissionCodes.CommunitiesView,
                    Name = "View Communities",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = communitiesCreateId,
                    Code = PermissionCodes.CommunitiesCreate,
                    Name = "Create Communities",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = communitiesUpdateId,
                    Code = PermissionCodes.CommunitiesUpdate,
                    Name = "Update Communities",
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new Permission
                {
                    Id = communitiesDeactivateId,
                    Code = PermissionCodes.CommunitiesDeactivate,
                    Name = "Deactivate Communities",
                    IsActive = true,
                    CreatedAt = createdAt,
                }
            );

        modelBuilder
            .Entity<RolePermission>()
            .HasData(
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000001"),
                    RoleId = adminRoleId,
                    PermissionId = usersCreateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000002"),
                    RoleId = adminRoleId,
                    PermissionId = usersViewId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000003"),
                    RoleId = adminRoleId,
                    PermissionId = usersUpdateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000004"),
                    RoleId = adminRoleId,
                    PermissionId = usersDeactivateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000005"),
                    RoleId = adminRoleId,
                    PermissionId = departmentsViewId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000006"),
                    RoleId = adminRoleId,
                    PermissionId = departmentsCreateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000007"),
                    RoleId = adminRoleId,
                    PermissionId = departmentsUpdateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000008"),
                    RoleId = adminRoleId,
                    PermissionId = departmentsDeactivateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000009"),
                    RoleId = adminRoleId,
                    PermissionId = lookupTypesViewId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000010"),
                    RoleId = adminRoleId,
                    PermissionId = lookupTypesCreateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000011"),
                    RoleId = adminRoleId,
                    PermissionId = lookupTypesUpdateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000012"),
                    RoleId = adminRoleId,
                    PermissionId = lookupTypesDeactivateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000013"),
                    RoleId = adminRoleId,
                    PermissionId = lookupValuesViewId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000014"),
                    RoleId = adminRoleId,
                    PermissionId = lookupValuesCreateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000015"),
                    RoleId = adminRoleId,
                    PermissionId = lookupValuesUpdateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000016"),
                    RoleId = adminRoleId,
                    PermissionId = lookupValuesDeactivateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000017"),
                    RoleId = adminRoleId,
                    PermissionId = organizationsViewId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000018"),
                    RoleId = adminRoleId,
                    PermissionId = organizationsCreateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000019"),
                    RoleId = adminRoleId,
                    PermissionId = organizationsUpdateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000020"),
                    RoleId = adminRoleId,
                    PermissionId = organizationsDeactivateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000021"),
                    RoleId = adminRoleId,
                    PermissionId = communitiesViewId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000022"),
                    RoleId = adminRoleId,
                    PermissionId = communitiesCreateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000023"),
                    RoleId = adminRoleId,
                    PermissionId = communitiesUpdateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                },
                new RolePermission
                {
                    Id = Guid.Parse("30000000-0000-0000-0000-000000000024"),
                    RoleId = adminRoleId,
                    PermissionId = communitiesDeactivateId,
                    IsActive = true,
                    CreatedAt = createdAt,
                }
            );
    }

    private static void ConfigureBase<TEntity>(ModelBuilder modelBuilder, string table)
        where TEntity : AuditableEntity
    {
        var entity = modelBuilder.Entity<TEntity>();
        entity.ToTable(table);
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        entity.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()").IsRequired();
        entity.Property(x => x.CreatedBy).HasColumnName("created_by");
        entity.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        entity.Property(x => x.UpdatedBy).HasColumnName("updated_by");
        entity.HasIndex(x => x.IsActive);
        entity.HasIndex(x => x.CreatedBy);
        entity.HasIndex(x => x.UpdatedBy);
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
