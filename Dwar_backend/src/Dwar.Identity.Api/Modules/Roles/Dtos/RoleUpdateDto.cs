using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Roles.Dtos;

public sealed class RoleUpdateDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
