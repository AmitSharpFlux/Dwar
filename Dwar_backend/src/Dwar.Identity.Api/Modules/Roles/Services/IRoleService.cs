using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Roles.Dtos;

namespace Dwar.Identity.Api.Modules.Roles.Services;

public interface IRoleService
{
    Task<PagedResult<RoleDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<RoleDetailDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<RoleDto?> CreateAsync(RoleCreateDto request, Guid? actorId, CancellationToken ct);
    Task<RoleDto?> UpdateAsync(Guid id, RoleUpdateDto request, Guid? actorId, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid? actorId, CancellationToken ct);
    Task<IReadOnlyCollection<RolePermissionDto>?> GetPermissionsAsync(Guid id, CancellationToken ct);
    Task<bool> AssignPermissionAsync(Guid id, Guid permissionId, Guid? actorId, CancellationToken ct);
    Task<bool> RemovePermissionAsync(Guid id, Guid permissionId, Guid? actorId, CancellationToken ct);
}
