using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Auth.Dtos;

public sealed class LoginRequestDto
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
