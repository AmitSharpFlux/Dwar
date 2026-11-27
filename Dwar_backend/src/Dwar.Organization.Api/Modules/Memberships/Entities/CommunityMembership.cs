using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Modules.Communities.Entities;

namespace Dwar.Organization.Api.Modules.Memberships.Entities;

public sealed class CommunityMembership : AuditableEntity
{
    public Guid CommunityId { get; set; }
    public Community Community { get; set; } = null!;
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public Guid StatusId { get; set; }
    public MembershipStatus Status { get; set; } = null!;
}
