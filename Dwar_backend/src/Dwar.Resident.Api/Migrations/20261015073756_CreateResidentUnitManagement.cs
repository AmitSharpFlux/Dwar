using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Resident.Api.Migrations
{
    /// <inheritdoc />
    public partial class CreateResidentUnitManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "buildings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_buildings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "integration_outbox",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    event_type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    aggregate_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    aggregate_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    last_error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_integration_outbox", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "internal_notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recipient_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    related_entity_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    related_entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_internal_notifications", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "resident_audit_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resident_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assignment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    before_values = table.Column<string>(type: "jsonb", nullable: true),
                    after_values = table.Column<string>(type: "jsonb", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resident_audit_events", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "residents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    phone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    resident_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_residents", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "units",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    building_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unit_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    floor_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    unit_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    occupancy_status_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_units", x => x.id);
                    table.ForeignKey(
                        name: "FK_units_buildings_building_id",
                        column: x => x.building_id,
                        principalTable: "buildings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "resident_community_scopes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    resident_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approval_status_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approval_status_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    rejection_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resident_community_scopes", x => x.id);
                    table.ForeignKey(
                        name: "FK_resident_community_scopes_residents_resident_id",
                        column: x => x.resident_id,
                        principalTable: "residents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "resident_unit_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    resident_scope_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resident_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    relationship_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_primary_contact = table.Column<bool>(type: "boolean", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resident_unit_assignments", x => x.id);
                    table.CheckConstraint("ck_assignment_dates", "end_date IS NULL OR end_date >= start_date");
                    table.ForeignKey(
                        name: "FK_resident_unit_assignments_resident_community_scopes_residen~",
                        column: x => x.resident_scope_id,
                        principalTable: "resident_community_scopes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_resident_unit_assignments_residents_resident_id",
                        column: x => x.resident_id,
                        principalTable: "residents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_resident_unit_assignments_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "idx_buildings_active",
                table: "buildings",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_buildings_community_id_code",
                table: "buildings",
                columns: new[] { "community_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_buildings_name",
                table: "buildings",
                column: "name")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "IX_buildings_organization_id_community_id_is_active",
                table: "buildings",
                columns: new[] { "organization_id", "community_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_integration_outbox_active",
                table: "integration_outbox",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_integration_outbox_idempotency_key",
                table: "integration_outbox",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_integration_outbox_processed_at_attempt_count",
                table: "integration_outbox",
                columns: new[] { "processed_at", "attempt_count" });

            migrationBuilder.CreateIndex(
                name: "idx_internal_notifications_active",
                table: "internal_notifications",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_internal_notifications_recipient_user_id_is_active_read_at",
                table: "internal_notifications",
                columns: new[] { "recipient_user_id", "is_active", "read_at" });

            migrationBuilder.CreateIndex(
                name: "idx_resident_audit_events_active",
                table: "resident_audit_events",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_resident_audit_events_organization_id_community_id_occurred~",
                table: "resident_audit_events",
                columns: new[] { "organization_id", "community_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "idx_resident_community_scopes_active",
                table: "resident_community_scopes",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_resident_community_scopes_organization_id_community_id_appr~",
                table: "resident_community_scopes",
                columns: new[] { "organization_id", "community_id", "approval_status_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_resident_community_scopes_resident_id_community_id",
                table: "resident_community_scopes",
                columns: new[] { "resident_id", "community_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_resident_unit_assignments_active",
                table: "resident_unit_assignments",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_resident_unit_assignments_resident_id_unit_id_is_active",
                table: "resident_unit_assignments",
                columns: new[] { "resident_id", "unit_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_resident_unit_assignments_resident_scope_id",
                table: "resident_unit_assignments",
                column: "resident_scope_id");

            migrationBuilder.CreateIndex(
                name: "IX_resident_unit_assignments_unit_id_is_active",
                table: "resident_unit_assignments",
                columns: new[] { "unit_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_residents_active",
                table: "residents",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_residents_last_name_first_name",
                table: "residents",
                columns: new[] { "last_name", "first_name" });

            migrationBuilder.CreateIndex(
                name: "IX_residents_user_id",
                table: "residents",
                column: "user_id",
                unique: true,
                filter: "user_id IS NOT NULL AND is_active = true");

            migrationBuilder.CreateIndex(
                name: "idx_units_active",
                table: "units",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_units_building_id",
                table: "units",
                column: "building_id");

            migrationBuilder.CreateIndex(
                name: "IX_units_building_id_unit_number",
                table: "units",
                columns: new[] { "building_id", "unit_number" },
                unique: true,
                filter: "building_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_units_community_id_unit_number",
                table: "units",
                columns: new[] { "community_id", "unit_number" },
                unique: true,
                filter: "building_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_units_organization_id_community_id_is_active",
                table: "units",
                columns: new[] { "organization_id", "community_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_units_unit_number",
                table: "units",
                column: "unit_number")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "integration_outbox");

            migrationBuilder.DropTable(
                name: "internal_notifications");

            migrationBuilder.DropTable(
                name: "resident_audit_events");

            migrationBuilder.DropTable(
                name: "resident_unit_assignments");

            migrationBuilder.DropTable(
                name: "resident_community_scopes");

            migrationBuilder.DropTable(
                name: "units");

            migrationBuilder.DropTable(
                name: "residents");

            migrationBuilder.DropTable(
                name: "buildings");
        }
    }
}
