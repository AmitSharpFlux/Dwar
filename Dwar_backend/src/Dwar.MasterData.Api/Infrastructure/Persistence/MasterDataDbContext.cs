using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Modules.Departments.Entities;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Infrastructure.Persistence;

public sealed class MasterDataDbContext(DbContextOptions<MasterDataDbContext> options) : DbContext(options)
{
    public DbSet<LookupType> LookupTypes => Set<LookupType>();
    public DbSet<LookupValue> LookupValues => Set<LookupValue>();
    public DbSet<Department> Departments => Set<Department>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");

        ConfigureBase<LookupType>(modelBuilder, "lookup_types");
        ConfigureBase<LookupValue>(modelBuilder, "lookup_values");
        ConfigureBase<Department>(modelBuilder, "departments");

        modelBuilder.Entity<LookupType>(entity =>
        {
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasColumnType("text");
            entity.HasIndex(x => x.Code, "UX_LookupTypes_Code").IsUnique().HasDatabaseName("ux_lookup_types_code");
            entity
                .HasIndex(x => x.Code, "IX_LookupTypes_Code_Trgm")
                .HasDatabaseName("idx_lookup_types_code_trgm")
                .HasMethod("gin")
                .HasOperators("gin_trgm_ops");
            entity.HasIndex(x => x.Name).HasDatabaseName("idx_lookup_types_name_trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
        });

        modelBuilder.Entity<LookupValue>(entity =>
        {
            entity.Property(x => x.LookupTypeId).HasColumnName("lookup_type_id").IsRequired();
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Label).HasColumnName("label").HasMaxLength(200).IsRequired();
            entity.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0).IsRequired();
            entity
                .HasOne(x => x.LookupType)
                .WithMany(x => x.Values)
                .HasForeignKey(x => x.LookupTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_lookup_values_lookup_types_lookup_type_id");
            entity.HasIndex(x => new { x.LookupTypeId, x.Code }).IsUnique().HasDatabaseName("ux_lookup_values_lookup_type_id_code");
            entity.HasIndex(x => new { x.LookupTypeId, x.IsActive }).HasDatabaseName("idx_lookup_values_type_active");
            entity.HasIndex(x => x.Label).HasDatabaseName("idx_lookup_values_label_trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
            entity.HasIndex(x => x.Code).HasDatabaseName("idx_lookup_values_code_trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0).IsRequired();
            entity.HasIndex(x => x.Code, "UX_Departments_Code").IsUnique().HasDatabaseName("ux_departments_code");
            entity
                .HasIndex(x => x.Code, "IX_Departments_Code_Trgm")
                .HasDatabaseName("idx_departments_code_trgm")
                .HasMethod("gin")
                .HasOperators("gin_trgm_ops");
            entity.HasIndex(x => x.Name).HasDatabaseName("idx_departments_name_trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
        });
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
        entity.HasIndex(x => x.CreatedBy).HasDatabaseName($"idx_{tableName}_created_by");
        entity.HasIndex(x => x.UpdatedBy).HasDatabaseName($"idx_{tableName}_updated_by");
    }
}
