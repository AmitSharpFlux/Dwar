using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Users.Dtos;

public sealed class UserCreateDto
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Optional roles to assign immediately.</summary>
    [MaxLength(20)]
    public List<Guid> RoleIds { get; set; } = [];
}
