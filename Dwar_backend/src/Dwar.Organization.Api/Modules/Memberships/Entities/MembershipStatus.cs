using Dwar.Organization.Api.Common;

namespace Dwar.Organization.Api.Modules.Memberships.Entities;

public sealed class MembershipStatus : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
