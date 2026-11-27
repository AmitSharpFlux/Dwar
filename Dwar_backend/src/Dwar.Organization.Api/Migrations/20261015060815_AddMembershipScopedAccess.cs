using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Dwar.Organization.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipScopedAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_organization_memberships_organization_active",
                table: "organization_memberships");

            migrationBuilder.DropIndex(
                name: "idx_organization_memberships_user_active",
                table: "organization_memberships");

            migrationBuilder.AddColumn<Guid>(
                name: "role_id",
                table: "organization_memberships",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "status_id",
                table: "organization_memberships",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "membership_invitations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: true),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_membership_invitations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "membership_statuses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_membership_statuses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "community_memberships",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_community_memberships", x => x.id);
                    table.ForeignKey(
                        name: "FK_community_memberships_communities_community_id",
                        column: x => x.community_id,
                        principalTable: "communities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_community_memberships_membership_statuses_status_id",
                        column: x => x.status_id,
                        principalTable: "membership_statuses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "membership_statuses",
                columns: new[] { "id", "code", "created_at", "created_by", "is_active", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { new Guid("40000000-0000-0000-0000-000000000001"), "PENDING", new DateTimeOffset(new DateTime(2026, 10, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, true, "Pending", null, null },
                    { new Guid("40000000-0000-0000-0000-000000000002"), "ACTIVE", new DateTimeOffset(new DateTime(2026, 10, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, true, "Active", null, null },
                    { new Guid("40000000-0000-0000-0000-000000000003"), "SUSPENDED", new DateTimeOffset(new DateTime(2026, 10, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, true, "Suspended", null, null },
                    { new Guid("40000000-0000-0000-0000-000000000004"), "REVOKED", new DateTimeOffset(new DateTime(2026, 10, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, true, "Revoked", null, null }
                });

            migrationBuilder.Sql("UPDATE organization_memberships SET role_id = '10000000-0000-0000-0000-000000000001', status_id = '40000000-0000-0000-0000-000000000002' WHERE role_id = '00000000-0000-0000-0000-000000000000' OR status_id = '00000000-0000-0000-0000-000000000000';");

            migrationBuilder.CreateIndex(
                name: "idx_organization_memberships_user_status_active",
                table: "organization_memberships",
                columns: new[] { "user_id", "status_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_memberships_status_id",
                table: "organization_memberships",
                column: "status_id");

            migrationBuilder.CreateIndex(
                name: "idx_community_memberships_active",
                table: "community_memberships",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_community_memberships_community_id_user_id",
                table: "community_memberships",
                columns: new[] { "community_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_community_memberships_status_id",
                table: "community_memberships",
                column: "status_id");

            migrationBuilder.CreateIndex(
                name: "IX_community_memberships_user_id_status_id_is_active",
                table: "community_memberships",
                columns: new[] { "user_id", "status_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_membership_invitations_active",
                table: "membership_invitations",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_membership_invitations_token_hash",
                table: "membership_invitations",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_membership_statuses_active",
                table: "membership_statuses",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ux_membership_statuses_code",
                table: "membership_statuses",
                column: "code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_organization_memberships_statuses",
                table: "organization_memberships",
                column: "status_id",
                principalTable: "membership_statuses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_organization_memberships_statuses",
                table: "organization_memberships");

            migrationBuilder.DropTable(
                name: "community_memberships");

            migrationBuilder.DropTable(
                name: "membership_invitations");

            migrationBuilder.DropTable(
                name: "membership_statuses");

            migrationBuilder.DropIndex(
                name: "idx_organization_memberships_user_status_active",
                table: "organization_memberships");

            migrationBuilder.DropIndex(
                name: "IX_organization_memberships_status_id",
                table: "organization_memberships");

            migrationBuilder.DropColumn(
                name: "role_id",
                table: "organization_memberships");

            migrationBuilder.DropColumn(
                name: "status_id",
                table: "organization_memberships");

            migrationBuilder.CreateIndex(
                name: "idx_organization_memberships_organization_active",
                table: "organization_memberships",
                columns: new[] { "organization_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_organization_memberships_user_active",
                table: "organization_memberships",
                columns: new[] { "user_id", "is_active" });
        }
    }
}
