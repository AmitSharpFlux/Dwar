using Dwar.Organization.Api.Common;

namespace Dwar.Organization.Api.Modules.Organizations.Entities;

public sealed class OrganizationRecord : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<OrganizationMembership> Memberships { get; set; } = [];
}
