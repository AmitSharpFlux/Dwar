using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Identity.Api.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Permissions for the gate module (Resident API): working the gate, viewing gate records and managing daily help.
    /// All three are granted to the Admin role. Idempotent, like GrantResidentPermissionsToAdmin.
    /// Other roles (e.g. Security Guard, Community Manager) get them through the Roles screen.
    /// </summary>
    [DbContext(typeof(IdentityDbContext))]
    [Migration("20261127110000_AddGatePermissions")]
    public partial class AddGatePermissions : Migration
    {
        private const string AdminRoleId = "10000000-0000-0000-0000-000000000001";

        private static readonly (string Id, string Code, string Name)[] Permissions =
        {
            ("20000000-0000-0000-0000-000000000045", "GATE_ENTRY_MANAGE", "Manage Gate Entry"),
            ("20000000-0000-0000-0000-000000000046", "GATE_LOGS_VIEW", "View Gate Records"),
            ("20000000-0000-0000-0000-000000000047", "DAILY_HELP_MANAGE", "Manage Daily Help"),
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (id, code, name) in Permissions)
            {
                migrationBuilder.Sql(
                    $"INSERT INTO permissions (id, code, name, is_active, created_at) VALUES ('{id}', '{code}', '{name}', true, now()) ON CONFLICT (code) DO NOTHING;"
                );
                migrationBuilder.Sql($"""
                    UPDATE role_permissions SET is_active = true WHERE role_id = '{AdminRoleId}' AND permission_id = (SELECT id FROM permissions WHERE code = '{code}');
                    INSERT INTO role_permissions (id, role_id, permission_id, is_active, created_at)
                    SELECT gen_random_uuid(), '{AdminRoleId}', p.id, true, now() FROM permissions p
                    WHERE p.code = '{code}'
                      AND NOT EXISTS (SELECT 1 FROM role_permissions rp WHERE rp.role_id = '{AdminRoleId}' AND rp.permission_id = p.id);
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (id, _, _) in Permissions)
            {
                migrationBuilder.Sql($"DELETE FROM role_permissions WHERE permission_id = '{id}';");
                migrationBuilder.Sql($"DELETE FROM permissions WHERE id = '{id}';");
            }
        }
    }
}
