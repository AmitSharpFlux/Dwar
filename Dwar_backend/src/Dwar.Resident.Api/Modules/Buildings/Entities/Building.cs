using Dwar.Resident.Api.Common;

namespace Dwar.Resident.Api.Modules.Buildings.Entities;

public sealed class Building : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
