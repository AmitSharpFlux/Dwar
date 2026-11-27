using Dwar.Identity.Api.Modules.Auth.Entities;

namespace Dwar.Identity.Api.Modules.Roles.Repositories;

public interface IRoleRepository
{
    Task<(IReadOnlyCollection<Role> Items, int TotalCount)> SearchAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<(IReadOnlyCollection<Role> Items, int TotalCount)> SearchActiveAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<Role?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Role?> GetByIdWithPermissionsAsync(Guid id, CancellationToken ct);
    Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken ct);
    Task<IReadOnlyCollection<Permission>> GetPermissionsAsync(Guid roleId, CancellationToken ct);
    Task<Permission?> GetActivePermissionAsync(Guid permissionId, CancellationToken ct);
    Task<RolePermission?> GetRolePermissionAsync(Guid roleId, Guid permissionId, CancellationToken ct);
    void Add(Role role);
    void AddRolePermission(RolePermission rolePermission);
}
