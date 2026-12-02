using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Resident.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPushNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "message_args",
                table: "internal_notifications",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "message_key",
                table: "internal_notifications",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "push_attempts",
                table: "internal_notifications",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "pushed_at",
                table: "internal_notifications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_key",
                table: "internal_notifications",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "device_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    platform = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_device_tokens", x => x.id);
                });

            // Notifications that existed before push was added must not be pushed when Firebase is switched on.
            migrationBuilder.Sql("UPDATE internal_notifications SET pushed_at = now() WHERE pushed_at IS NULL;");

            migrationBuilder.CreateIndex(
                name: "ix_internal_notifications_push_pending",
                table: "internal_notifications",
                columns: new[] { "pushed_at", "created_at" },
                filter: "pushed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "idx_device_tokens_active",
                table: "device_tokens",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_device_tokens_token",
                table: "device_tokens",
                column: "token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_device_tokens_user_id_is_active",
                table: "device_tokens",
                columns: new[] { "user_id", "is_active" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "device_tokens");

            migrationBuilder.DropIndex(
                name: "ix_internal_notifications_push_pending",
                table: "internal_notifications");

            migrationBuilder.DropColumn(
                name: "message_args",
                table: "internal_notifications");

            migrationBuilder.DropColumn(
                name: "message_key",
                table: "internal_notifications");

            migrationBuilder.DropColumn(
                name: "push_attempts",
                table: "internal_notifications");

            migrationBuilder.DropColumn(
                name: "pushed_at",
                table: "internal_notifications");

            migrationBuilder.DropColumn(
                name: "title_key",
                table: "internal_notifications");
        }
    }
}
