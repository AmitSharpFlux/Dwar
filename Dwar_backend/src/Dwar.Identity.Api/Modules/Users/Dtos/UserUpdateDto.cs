using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Users.Dtos;

public sealed class UserUpdateDto
{
    [Required]
    public bool? IsActive { get; set; }
}
