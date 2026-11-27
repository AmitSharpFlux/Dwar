using System.ComponentModel.DataAnnotations;

namespace Dwar.Organization.Api.Modules.Organizations.Dtos;

public sealed class OrganizationUpdateDto
{
    [Required, MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }
}
