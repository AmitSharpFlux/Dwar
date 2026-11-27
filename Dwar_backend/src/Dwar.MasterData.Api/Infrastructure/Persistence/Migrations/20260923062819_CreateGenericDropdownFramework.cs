using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.MasterData.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateGenericDropdownFramework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "departments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_departments", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "lookup_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lookup_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "lookup_values",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    lookup_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    label = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lookup_values", x => x.id);
                    table.ForeignKey(
                        name: "fk_lookup_values_lookup_types_lookup_type_id",
                        column: x => x.lookup_type_id,
                        principalTable: "lookup_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "idx_departments_active",
                table: "departments",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "idx_departments_created_by",
                table: "departments",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "idx_departments_name_trgm",
                table: "departments",
                column: "name")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "idx_departments_updated_by",
                table: "departments",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ux_departments_code",
                table: "departments",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_lookup_types_active",
                table: "lookup_types",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "idx_lookup_types_created_by",
                table: "lookup_types",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "idx_lookup_types_updated_by",
                table: "lookup_types",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ux_lookup_types_code",
                table: "lookup_types",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_lookup_values_active",
                table: "lookup_values",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "idx_lookup_values_created_by",
                table: "lookup_values",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "idx_lookup_values_label_trgm",
                table: "lookup_values",
                column: "label")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "idx_lookup_values_type_active",
                table: "lookup_values",
                columns: new[] { "lookup_type_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_lookup_values_updated_by",
                table: "lookup_values",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ux_lookup_values_lookup_type_id_code",
                table: "lookup_values",
                columns: new[] { "lookup_type_id", "code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "departments");

            migrationBuilder.DropTable(
                name: "lookup_values");

            migrationBuilder.DropTable(
                name: "lookup_types");
        }
    }
}
