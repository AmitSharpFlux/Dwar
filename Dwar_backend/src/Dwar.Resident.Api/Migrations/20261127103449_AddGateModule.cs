using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Resident.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddGateModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "daily_help",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    passcode = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_daily_help", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "gate_alerts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    alert_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    raised_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    acknowledged_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    acknowledged_by = table.Column<Guid>(type: "uuid", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gate_alerts", x => x.id);
                    table.ForeignKey(
                        name: "FK_gate_alerts_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "gate_passes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visitor_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    visitor_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    visitor_phone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    company = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    code = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    max_entries = table.Column<int>(type: "integer", nullable: false),
                    used_entries = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    version = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gate_passes", x => x.id);
                    table.CheckConstraint("ck_gate_passes_dates", "valid_until > valid_from");
                    table.CheckConstraint("ck_gate_passes_entries", "max_entries >= 1 AND used_entries >= 0 AND used_entries <= max_entries");
                    table.ForeignKey(
                        name: "FK_gate_passes_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "gate_visits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visitor_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    visitor_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    visitor_phone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    company = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    vehicle_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    guest_count = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    pass_id = table.Column<Guid>(type: "uuid", nullable: true),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                    decision_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    checked_in_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    checked_in_by = table.Column<Guid>(type: "uuid", nullable: true),
                    checked_out_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    checked_out_by = table.Column<Guid>(type: "uuid", nullable: true),
                    collection_code = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: true),
                    collected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    collected_by = table.Column<Guid>(type: "uuid", nullable: true),
                    gate_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    version = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gate_visits", x => x.id);
                    table.CheckConstraint("ck_gate_visits_guest_count", "guest_count BETWEEN 1 AND 50");
                    table.ForeignKey(
                        name: "FK_gate_visits_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "resident_vehicles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    registration_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    vehicle_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resident_vehicles", x => x.id);
                    table.ForeignKey(
                        name: "FK_resident_vehicles_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "daily_help_attendance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    daily_help_id = table.Column<Guid>(type: "uuid", nullable: false),
                    checked_in_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    checked_in_by = table.Column<Guid>(type: "uuid", nullable: false),
                    checked_out_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    checked_out_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_daily_help_attendance", x => x.id);
                    table.CheckConstraint("ck_daily_help_attendance_times", "checked_out_at IS NULL OR checked_out_at >= checked_in_at");
                    table.ForeignKey(
                        name: "FK_daily_help_attendance_daily_help_daily_help_id",
                        column: x => x.daily_help_id,
                        principalTable: "daily_help",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "daily_help_units",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    daily_help_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_daily_help_units", x => x.id);
                    table.ForeignKey(
                        name: "FK_daily_help_units_daily_help_daily_help_id",
                        column: x => x.daily_help_id,
                        principalTable: "daily_help",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_daily_help_units_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "idx_daily_help_active",
                table: "daily_help",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_daily_help_community_id_passcode",
                table: "daily_help",
                columns: new[] { "community_id", "passcode" },
                unique: true,
                filter: "is_active = true");

            migrationBuilder.CreateIndex(
                name: "IX_daily_help_organization_id_community_id_is_active",
                table: "daily_help",
                columns: new[] { "organization_id", "community_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_daily_help_attendance_active",
                table: "daily_help_attendance",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_daily_help_attendance_community_id_checked_in_at",
                table: "daily_help_attendance",
                columns: new[] { "community_id", "checked_in_at" });

            migrationBuilder.CreateIndex(
                name: "ux_daily_help_attendance_open",
                table: "daily_help_attendance",
                column: "daily_help_id",
                unique: true,
                filter: "checked_out_at IS NULL AND is_active = true");

            migrationBuilder.CreateIndex(
                name: "idx_daily_help_units_active",
                table: "daily_help_units",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_daily_help_units_daily_help_id_unit_id",
                table: "daily_help_units",
                columns: new[] { "daily_help_id", "unit_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_daily_help_units_unit_id_is_active",
                table: "daily_help_units",
                columns: new[] { "unit_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "idx_gate_alerts_active",
                table: "gate_alerts",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_gate_alerts_organization_id_community_id_status_raised_at",
                table: "gate_alerts",
                columns: new[] { "organization_id", "community_id", "status", "raised_at" });

            migrationBuilder.CreateIndex(
                name: "IX_gate_alerts_unit_id",
                table: "gate_alerts",
                column: "unit_id");

            migrationBuilder.CreateIndex(
                name: "idx_gate_passes_active",
                table: "gate_passes",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_gate_passes_community_id_code_status",
                table: "gate_passes",
                columns: new[] { "community_id", "code", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_gate_passes_unit_id_valid_from",
                table: "gate_passes",
                columns: new[] { "unit_id", "valid_from" });

            migrationBuilder.CreateIndex(
                name: "idx_gate_visits_active",
                table: "gate_visits",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_gate_visits_community_id_collection_code",
                table: "gate_visits",
                columns: new[] { "community_id", "collection_code" },
                filter: "collection_code IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_gate_visits_organization_id_community_id_status_requested_at",
                table: "gate_visits",
                columns: new[] { "organization_id", "community_id", "status", "requested_at" });

            migrationBuilder.CreateIndex(
                name: "IX_gate_visits_unit_id_requested_at",
                table: "gate_visits",
                columns: new[] { "unit_id", "requested_at" });

            migrationBuilder.CreateIndex(
                name: "idx_resident_vehicles_active",
                table: "resident_vehicles",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_resident_vehicles_community_id_registration_number",
                table: "resident_vehicles",
                columns: new[] { "community_id", "registration_number" },
                unique: true,
                filter: "is_active = true");

            migrationBuilder.CreateIndex(
                name: "IX_resident_vehicles_unit_id_is_active",
                table: "resident_vehicles",
                columns: new[] { "unit_id", "is_active" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "daily_help_attendance");

            migrationBuilder.DropTable(
                name: "daily_help_units");

            migrationBuilder.DropTable(
                name: "gate_alerts");

            migrationBuilder.DropTable(
                name: "gate_passes");

            migrationBuilder.DropTable(
                name: "gate_visits");

            migrationBuilder.DropTable(
                name: "resident_vehicles");

            migrationBuilder.DropTable(
                name: "daily_help");
        }
    }
}
