using System.ComponentModel.DataAnnotations;

namespace Dwar.Resident.Api.Modules.Buildings.Dtos;

public sealed record BuildingDto(
    Guid Id,
    Guid OrganizationId,
    Guid CommunityId,
    string Code,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt
);

public sealed class BuildingRequest
{
    [Required]
    public Guid? OrganizationId { get; set; }

    [Required]
    public Guid? CommunityId { get; set; }

    [Required, MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
}
