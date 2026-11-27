using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Modules.Roles.Repositories;

public sealed class RoleRepository(IdentityDbContext db) : IRoleRepository
{
    public async Task<(IReadOnlyCollection<Role> Items, int TotalCount)> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = db.Roles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<Role?> GetByIdAsync(Guid id, CancellationToken ct) => db.Roles.SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<(IReadOnlyCollection<Role> Items, int TotalCount)> SearchActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = db.Roles.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<Role?> GetByIdWithPermissionsAsync(Guid id, CancellationToken ct) =>
        db
            .Roles.AsNoTracking()
            .Include(x => x.RolePermissions.Where(link => link.IsActive && link.Permission.IsActive))
                .ThenInclude(link => link.Permission)
            .SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken ct) =>
        db.Roles.AnyAsync(x => x.Name == name && (!excludingId.HasValue || x.Id != excludingId), ct);

    public async Task<IReadOnlyCollection<Permission>> GetPermissionsAsync(Guid roleId, CancellationToken ct) =>
        await db
            .RolePermissions.AsNoTracking()
            .Where(x => x.RoleId == roleId && x.IsActive && x.Permission.IsActive)
            .Select(x => x.Permission)
            .OrderBy(x => x.Code)
            .ToListAsync(ct);

    public Task<Permission?> GetActivePermissionAsync(Guid id, CancellationToken ct) =>
        db.Permissions.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);

    public Task<RolePermission?> GetRolePermissionAsync(Guid roleId, Guid permissionId, CancellationToken ct) =>
        db.RolePermissions.SingleOrDefaultAsync(x => x.RoleId == roleId && x.PermissionId == permissionId, ct);

    public void Add(Role role) => db.Roles.Add(role);

    public void AddRolePermission(RolePermission link) => db.RolePermissions.Add(link);
}
