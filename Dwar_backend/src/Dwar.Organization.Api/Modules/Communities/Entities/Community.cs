using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Modules.Organizations.Entities;

namespace Dwar.Organization.Api.Modules.Communities.Entities;

public sealed class Community : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public OrganizationRecord Organization { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
