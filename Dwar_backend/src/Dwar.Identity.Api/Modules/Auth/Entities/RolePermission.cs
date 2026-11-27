using Dwar.Identity.Api.Common;

namespace Dwar.Identity.Api.Modules.Auth.Entities;

public sealed class RolePermission : AuditableEntity
{
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
    public Guid PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;
}
