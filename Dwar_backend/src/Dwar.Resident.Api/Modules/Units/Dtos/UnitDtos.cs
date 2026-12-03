using System.ComponentModel.DataAnnotations;

namespace Dwar.Resident.Api.Modules.Units.Dtos;

public sealed record UnitDto(
    Guid Id,
    Guid OrganizationId,
    Guid CommunityId,
    Guid? BuildingId,
    string UnitNumber,
    string? FloorNumber,
    Guid UnitTypeId,
    Guid OccupancyStatusId,
    bool IsActive,
    decimal? AreaSqFt = null
);

public sealed class UnitRequest
{
    [Required]
    public Guid? OrganizationId { get; set; }

    [Required]
    public Guid? CommunityId { get; set; }
    public Guid? BuildingId { get; set; }

    [Required, MaxLength(30)]
    public string UnitNumber { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? FloorNumber { get; set; }

    [Required]
    public Guid? UnitTypeId { get; set; }

    [Required]
    public Guid? OccupancyStatusId { get; set; }

    /// <summary>Chargeable area for maintenance billing (sq ft).</summary>
    [Range(1, 1_000_000)]
    public decimal? AreaSqFt { get; set; }
}
