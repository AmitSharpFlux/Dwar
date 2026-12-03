using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Resident.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "area_sq_ft",
                table: "units",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "attachment_file_ids",
                table: "email_messages",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "billing_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rate_per_sq_ft = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    billing_day = table.Column<int>(type: "integer", nullable: false),
                    due_days = table.Column<int>(type: "integer", nullable: false),
                    auto_generate = table.Column<bool>(type: "boolean", nullable: false),
                    late_fee_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    late_fee_value = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    late_fee_grace_days = table.Column<int>(type: "integer", nullable: false),
                    reminder_days_before = table.Column<int>(type: "integer", nullable: false),
                    reminder_every_days = table.Column<int>(type: "integer", nullable: false),
                    payment_instructions = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    society_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    society_address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    last_auto_generated_month = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_billing_settings", x => x.id);
                    table.CheckConstraint("ck_billing_settings_day", "billing_day BETWEEN 1 AND 28");
                    table.CheckConstraint("ck_billing_settings_rate", "rate_per_sq_ft >= 0 AND late_fee_value >= 0");
                });

            migrationBuilder.CreateTable(
                name: "bills",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    period = table.Column<DateOnly>(type: "date", nullable: false),
                    bill_date = table.Column<DateOnly>(type: "date", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    area_sq_ft = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    rate_per_sq_ft = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    amount_paid = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    paid_on = table.Column<DateOnly>(type: "date", nullable: true),
                    late_fee_applied = table.Column<bool>(type: "boolean", nullable: false),
                    due_soon_reminder_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_overdue_reminder_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    overdue_reminders = table.Column<int>(type: "integer", nullable: false),
                    cancel_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    pdf_file_id = table.Column<Guid>(type: "uuid", nullable: true),
                    version = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bills", x => x.id);
                    table.CheckConstraint("ck_bills_amounts", "total >= 0 AND amount_paid >= 0");
                });

            migrationBuilder.CreateTable(
                name: "bill_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    bill_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bill_lines", x => x.id);
                    table.ForeignKey(
                        name: "FK_bill_lines_bills_bill_id",
                        column: x => x.bill_id,
                        principalTable: "bills",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bill_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    community_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bill_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receipt_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    paid_on = table.Column<DateOnly>(type: "date", nullable: false),
                    method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    is_voided = table.Column<bool>(type: "boolean", nullable: false),
                    void_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    voided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    receipt_file_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bill_payments", x => x.id);
                    table.CheckConstraint("ck_bill_payments_amount", "amount > 0");
                    table.ForeignKey(
                        name: "FK_bill_payments_bills_bill_id",
                        column: x => x.bill_id,
                        principalTable: "bills",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "idx_bill_lines_active",
                table: "bill_lines",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_bill_lines_bill_id",
                table: "bill_lines",
                column: "bill_id");

            migrationBuilder.CreateIndex(
                name: "idx_bill_payments_active",
                table: "bill_payments",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_bill_payments_bill_id_is_voided",
                table: "bill_payments",
                columns: new[] { "bill_id", "is_voided" });

            migrationBuilder.CreateIndex(
                name: "IX_bill_payments_community_id_paid_on",
                table: "bill_payments",
                columns: new[] { "community_id", "paid_on" });

            migrationBuilder.CreateIndex(
                name: "IX_bill_payments_community_id_receipt_number",
                table: "bill_payments",
                columns: new[] { "community_id", "receipt_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_billing_settings_active",
                table: "billing_settings",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_billing_settings_community_id",
                table: "billing_settings",
                column: "community_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_bills_active",
                table: "bills",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_bills_community_id_number",
                table: "bills",
                columns: new[] { "community_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bills_organization_id_community_id_period_status",
                table: "bills",
                columns: new[] { "organization_id", "community_id", "period", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_bills_status_due_date",
                table: "bills",
                columns: new[] { "status", "due_date" });

            migrationBuilder.CreateIndex(
                name: "IX_bills_unit_id_period",
                table: "bills",
                columns: new[] { "unit_id", "period" },
                unique: true,
                filter: "status <> 'CANCELLED'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bill_lines");

            migrationBuilder.DropTable(
                name: "bill_payments");

            migrationBuilder.DropTable(
                name: "billing_settings");

            migrationBuilder.DropTable(
                name: "bills");

            migrationBuilder.DropColumn(
                name: "area_sq_ft",
                table: "units");

            migrationBuilder.DropColumn(
                name: "attachment_file_ids",
                table: "email_messages");
        }
    }
}
