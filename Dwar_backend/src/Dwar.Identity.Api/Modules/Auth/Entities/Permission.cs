using Dwar.Identity.Api.Common;

namespace Dwar.Identity.Api.Modules.Auth.Entities;

public sealed class Permission : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
