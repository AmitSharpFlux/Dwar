using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Modules.Permissions.Repositories;

public sealed class PermissionRepository(IdentityDbContext db) : IPermissionRepository
{
    public async Task<(IReadOnlyCollection<Permission> Items, int TotalCount)> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = db.Permissions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<(IReadOnlyCollection<Permission> Items, int TotalCount)> SearchActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = db.Permissions.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }
}
