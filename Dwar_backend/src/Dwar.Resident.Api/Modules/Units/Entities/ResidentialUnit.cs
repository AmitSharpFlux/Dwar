using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Buildings.Entities;

namespace Dwar.Resident.Api.Modules.Units.Entities;

public sealed class ResidentialUnit : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid? BuildingId { get; set; }
    public Building? Building { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? FloorNumber { get; set; }
    public Guid UnitTypeId { get; set; }
    public Guid OccupancyStatusId { get; set; }

    /// <summary>Chargeable area in square feet; maintenance = area × the community's rate per sq ft.</summary>
    public decimal? AreaSqFt { get; set; }
}
