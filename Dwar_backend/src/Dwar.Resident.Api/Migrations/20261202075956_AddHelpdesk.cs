using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Resident.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddHelpdesk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "helpdesk_tickets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_common_area = table.Column<bool>(type: "boolean", nullable: false),
                    category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    priority = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    raised_by = table.Column<Guid>(type: "uuid", nullable: false),
                    raised_by_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    assigned_to = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_to_name = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    assigned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    due_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reopen_count = table.Column<int>(type: "integer", nullable: false),
                    rating = table.Column<int>(type: "integer", nullable: true),
                    rating_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    last_activity_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_helpdesk_tickets", x => x.id);
                    table.CheckConstraint("ck_helpdesk_tickets_rating", "rating IS NULL OR rating BETWEEN 1 AND 5");
                });

            migrationBuilder.CreateTable(
                name: "helpdesk_updates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    author_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    author_name = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    by_staff = table.Column<bool>(type: "boolean", nullable: false),
                    body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    from_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    to_value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    is_internal = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_helpdesk_updates", x => x.id);
                    table.ForeignKey(
                        name: "FK_helpdesk_updates_helpdesk_tickets_ticket_id",
                        column: x => x.ticket_id,
                        principalTable: "helpdesk_tickets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_helpdesk_tickets_active",
                table: "helpdesk_tickets",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_helpdesk_tickets_assigned_to_status",
                table: "helpdesk_tickets",
                columns: new[] { "assigned_to", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_helpdesk_tickets_community_id_number",
                table: "helpdesk_tickets",
                columns: new[] { "community_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_helpdesk_tickets_organization_id_community_id_status_last_a~",
                table: "helpdesk_tickets",
                columns: new[] { "organization_id", "community_id", "status", "last_activity_at" });

            migrationBuilder.CreateIndex(
                name: "IX_helpdesk_tickets_status_resolved_at",
                table: "helpdesk_tickets",
                columns: new[] { "status", "resolved_at" });

            migrationBuilder.CreateIndex(
                name: "IX_helpdesk_tickets_unit_id_status",
                table: "helpdesk_tickets",
                columns: new[] { "unit_id", "status" });

            migrationBuilder.CreateIndex(
                name: "idx_helpdesk_updates_active",
                table: "helpdesk_updates",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_helpdesk_updates_ticket_id_created_at",
                table: "helpdesk_updates",
                columns: new[] { "ticket_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "helpdesk_updates");

            migrationBuilder.DropTable(
                name: "helpdesk_tickets");
        }
    }
}
