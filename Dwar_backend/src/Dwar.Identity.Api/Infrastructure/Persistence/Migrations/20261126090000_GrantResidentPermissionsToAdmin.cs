using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Identity.Api.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Grants the Building/Unit/Resident/Report permissions (seeded in SeedResidentManagementPermissions) to the
    /// Admin role, and renames them to the "Verb Entity" style used by every other permission.
    /// Idempotent: safe on databases where the grants were already added through the Roles screen.
    /// </summary>
    [DbContext(typeof(IdentityDbContext))]
    [Migration("20261126090000_GrantResidentPermissionsToAdmin")]
    public partial class GrantResidentPermissionsToAdmin : Migration
    {
        private const string AdminRoleId = "10000000-0000-0000-0000-000000000001";

        private static readonly (string Id, string Name, string OldName)[] Permissions =
        {
            ("20000000-0000-0000-0000-000000000025", "View Buildings", "buildings view"),
            ("20000000-0000-0000-0000-000000000026", "Create Buildings", "buildings create"),
            ("20000000-0000-0000-0000-000000000027", "Update Buildings", "buildings update"),
            ("20000000-0000-0000-0000-000000000028", "Deactivate Buildings", "buildings deactivate"),
            ("20000000-0000-0000-0000-000000000029", "View Units", "units view"),
            ("20000000-0000-0000-0000-000000000030", "Create Units", "units create"),
            ("20000000-0000-0000-0000-000000000031", "Update Units", "units update"),
            ("20000000-0000-0000-0000-000000000032", "Deactivate Units", "units deactivate"),
            ("20000000-0000-0000-0000-000000000033", "View Residents", "residents view"),
            ("20000000-0000-0000-0000-000000000034", "View Resident Contact Details", "residents view contact"),
            ("20000000-0000-0000-0000-000000000035", "Create Residents", "residents create"),
            ("20000000-0000-0000-0000-000000000036", "Update Residents", "residents update"),
            ("20000000-0000-0000-0000-000000000037", "Deactivate Residents", "residents deactivate"),
            ("20000000-0000-0000-0000-000000000038", "Reactivate Residents", "residents reactivate"),
            ("20000000-0000-0000-0000-000000000039", "Resubmit Residents", "residents resubmit"),
            ("20000000-0000-0000-0000-000000000040", "Assign Resident Units", "residents assign unit"),
            ("20000000-0000-0000-0000-000000000041", "Remove Resident Units", "residents remove unit"),
            ("20000000-0000-0000-0000-000000000042", "Approve Residents", "residents approve"),
            ("20000000-0000-0000-0000-000000000043", "Reject Residents", "residents reject"),
            ("20000000-0000-0000-0000-000000000044", "View Resident Reports", "resident reports view"),
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (id, name, _) in Permissions)
            {
                migrationBuilder.Sql($"UPDATE permissions SET name = '{name}' WHERE id = '{id}';");
                // Re-activate an existing (possibly removed) grant, or insert a new one.
                migrationBuilder.Sql($"""
                    UPDATE role_permissions SET is_active = true WHERE role_id = '{AdminRoleId}' AND permission_id = '{id}';
                    INSERT INTO role_permissions (id, role_id, permission_id, is_active, created_at)
                    SELECT gen_random_uuid(), '{AdminRoleId}', '{id}', true, now()
                    WHERE NOT EXISTS (SELECT 1 FROM role_permissions WHERE role_id = '{AdminRoleId}' AND permission_id = '{id}');
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (id, _, oldName) in Permissions)
                migrationBuilder.Sql($"UPDATE permissions SET name = '{oldName}' WHERE id = '{id}';");
            // Grants are intentionally left in place: removing them could lock admins out of data they now manage.
        }
    }
}
