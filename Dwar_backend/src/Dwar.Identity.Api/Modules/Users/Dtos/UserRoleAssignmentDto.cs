using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Users.Dtos;

public sealed class UserRoleAssignmentDto
{
    [Required]
    public Guid? RoleId { get; set; }
}
