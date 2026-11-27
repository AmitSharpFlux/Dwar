using Dwar.Organization.Api.Common;

namespace Dwar.Organization.Api.Modules.Memberships.Entities;

public sealed class MembershipInvitation : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? CommunityId { get; set; }
    public string Email { get; set; } = string.Empty;
    public Guid RoleId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
}
