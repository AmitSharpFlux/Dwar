using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Roles.Dtos;

public sealed class RoleCreateDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}
