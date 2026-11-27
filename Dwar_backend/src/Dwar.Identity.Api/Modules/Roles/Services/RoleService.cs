using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Dwar.Identity.Api.Modules.Roles.Dtos;
using Dwar.Identity.Api.Modules.Roles.Repositories;

namespace Dwar.Identity.Api.Modules.Roles.Services;

public sealed class RoleService(IRoleRepository repository, IUnitOfWork unitOfWork) : IRoleService
{
    public async Task<PagedResult<RoleDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
        var (items, total) = await repository.SearchAsync(search, page, pageSize, ct);
        return new()
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<RoleDetailDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var role = await repository.GetByIdWithPermissionsAsync(id, ct);
        return role is null
            ? null
            : new RoleDetailDto(
                role.Id,
                role.Name,
                role.IsActive,
                role.RolePermissions.Select(link => new RolePermissionDto(link.Permission.Id, link.Permission.Code, link.Permission.Name))
                    .ToArray(),
                role.CreatedAt,
                role.UpdatedAt
            );
    }

    public async Task<RoleDto?> CreateAsync(RoleCreateDto request, Guid? actorId, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (name.Length == 0 || await repository.NameExistsAsync(name, null, ct))
            return null;
        var role = new Role { Name = name, CreatedBy = actorId };
        repository.Add(role);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(role);
    }

    public async Task<RoleDto?> UpdateAsync(Guid id, RoleUpdateDto request, Guid? actorId, CancellationToken ct)
    {
        var role = await repository.GetByIdAsync(id, ct);
        var name = request.Name.Trim();
        if (role is null || name.Length == 0 || await repository.NameExistsAsync(name, id, ct))
            return null;
        role.Name = name;
        role.IsActive = request.IsActive;
        Audit(role, actorId);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(role);
    }

    public async Task<bool> DeactivateAsync(Guid id, Guid? actorId, CancellationToken ct)
    {
        var role = await repository.GetByIdAsync(id, ct);
        if (role is null || !role.IsActive)
            return false;
        role.IsActive = false;
        Audit(role, actorId);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyCollection<RolePermissionDto>?> GetPermissionsAsync(Guid id, CancellationToken ct)
    {
        if (await repository.GetByIdAsync(id, ct) is null)
            return null;
        return (await repository.GetPermissionsAsync(id, ct)).Select(x => new RolePermissionDto(x.Id, x.Code, x.Name)).ToArray();
    }

    public async Task<bool> AssignPermissionAsync(Guid id, Guid permissionId, Guid? actorId, CancellationToken ct)
    {
        var role = await repository.GetByIdAsync(id, ct);
        if (role is null || !role.IsActive || await repository.GetActivePermissionAsync(permissionId, ct) is null)
            return false;
        var link = await repository.GetRolePermissionAsync(id, permissionId, ct);
        if (link is null)
            repository.AddRolePermission(
                new RolePermission
                {
                    RoleId = id,
                    PermissionId = permissionId,
                    CreatedBy = actorId,
                }
            );
        else
        {
            link.IsActive = true;
            Audit(link, actorId);
        }
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RemovePermissionAsync(Guid id, Guid permissionId, Guid? actorId, CancellationToken ct)
    {
        var link = await repository.GetRolePermissionAsync(id, permissionId, ct);
        if (link is null || !link.IsActive)
            return false;
        link.IsActive = false;
        Audit(link, actorId);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    private static RoleDto Map(Role x) => new(x.Id, x.Name, x.IsActive, x.CreatedAt, x.UpdatedAt);

    private static void Audit(AuditableEntity x, Guid? actorId)
    {
        x.UpdatedAt = DateTimeOffset.UtcNow;
        x.UpdatedBy = actorId;
    }
}
