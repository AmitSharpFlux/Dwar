using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Modules.Memberships.Entities;

namespace Dwar.Organization.Api.Modules.Organizations.Entities;

public sealed class OrganizationMembership : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public OrganizationRecord Organization { get; set; } = null!;
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public Guid StatusId { get; set; }
    public MembershipStatus Status { get; set; } = null!;
}
