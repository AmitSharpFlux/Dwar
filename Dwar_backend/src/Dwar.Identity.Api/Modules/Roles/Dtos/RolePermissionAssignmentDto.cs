using System.ComponentModel.DataAnnotations;

namespace Dwar.Identity.Api.Modules.Roles.Dtos;

public sealed class RolePermissionAssignmentDto
{
    [Required]
    public Guid? PermissionId { get; set; }
}
