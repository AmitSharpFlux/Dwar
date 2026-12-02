using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Auth.Dtos;

public sealed class ForgotPasswordRequestDto
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Language of the email: en, mr or hi.</summary>
    [StringLength(10)]
    public string? Language { get; set; }
}

public sealed class ResetPasswordRequestDto
{
    [Required, StringLength(200, MinimumLength = 20)]
    public string Token { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;

    [StringLength(10)]
    public string? Language { get; set; }
}
