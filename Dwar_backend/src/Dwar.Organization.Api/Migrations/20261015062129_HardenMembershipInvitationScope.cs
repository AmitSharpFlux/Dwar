using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwar.Organization.Api.Migrations
{
    /// <inheritdoc />
    public partial class HardenMembershipInvitationScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "idx_membership_invitations_community",
                table: "membership_invitations",
                column: "community_id");

            migrationBuilder.CreateIndex(
                name: "idx_membership_invitations_organization",
                table: "membership_invitations",
                column: "organization_id");

            migrationBuilder.AddForeignKey(
                name: "fk_membership_invitations_communities",
                table: "membership_invitations",
                column: "community_id",
                principalTable: "communities",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_membership_invitations_organizations",
                table: "membership_invitations",
                column: "organization_id",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_membership_invitations_communities",
                table: "membership_invitations");

            migrationBuilder.DropForeignKey(
                name: "fk_membership_invitations_organizations",
                table: "membership_invitations");

            migrationBuilder.DropIndex(
                name: "idx_membership_invitations_community",
                table: "membership_invitations");

            migrationBuilder.DropIndex(
                name: "idx_membership_invitations_organization",
                table: "membership_invitations");
        }
    }
}
