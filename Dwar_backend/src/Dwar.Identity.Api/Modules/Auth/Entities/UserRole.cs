using Dwar.Identity.Api.Common;

namespace Dwar.Identity.Api.Modules.Auth.Entities;

public sealed class UserRole : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
}
