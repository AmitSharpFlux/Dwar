using System.ComponentModel.DataAnnotations;

namespace Dwar.Organization.Api.Modules.Communities.Dtos;

public sealed class CommunityUpdateDto
{
    [Required]
    public Guid OrganizationId { get; set; }

    [Required, MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }
}
