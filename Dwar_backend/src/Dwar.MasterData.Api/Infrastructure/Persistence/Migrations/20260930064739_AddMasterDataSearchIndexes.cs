using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.MasterData.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMasterDataSearchIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "idx_lookup_values_code_trgm",
                table: "lookup_values",
                column: "code")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "idx_lookup_types_code_trgm",
                table: "lookup_types",
                column: "code")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "idx_lookup_types_name_trgm",
                table: "lookup_types",
                column: "name")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "idx_departments_code_trgm",
                table: "departments",
                column: "code")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_lookup_values_code_trgm",
                table: "lookup_values");

            migrationBuilder.DropIndex(
                name: "idx_lookup_types_code_trgm",
                table: "lookup_types");

            migrationBuilder.DropIndex(
                name: "idx_lookup_types_name_trgm",
                table: "lookup_types");

            migrationBuilder.DropIndex(
                name: "idx_departments_code_trgm",
                table: "departments");
        }
    }
}
