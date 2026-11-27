using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Buildings.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Buildings.Repositories;

public sealed class BuildingRepository(ResidentDbContext db) : IBuildingRepository
{
    public async Task<(IReadOnlyCollection<Building>, int)> SearchAsync(
        Guid organizationId,
        Guid communityId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var q = db
            .Buildings.AsNoTracking()
            .Where(x => x.OrganizationId == organizationId && x.CommunityId == communityId && (includeInactive || x.IsActive));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search.Trim()}%";
            q = q.Where(x => EF.Functions.ILike(x.Code, p) || EF.Functions.ILike(x.Name, p));
        }
        var count = await q.CountAsync(ct);
        return (await q.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct), count);
    }

    public Task<Building?> GetAsync(
        Guid id,
        Guid organizationId,
        Guid communityId,
        bool tracking,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var q = tracking ? db.Buildings.AsQueryable() : db.Buildings.AsNoTracking();
        return q.SingleOrDefaultAsync(
            x => x.Id == id && x.OrganizationId == organizationId && x.CommunityId == communityId && (includeInactive || x.IsActive),
            ct
        );
    }

    public Task<bool> CodeExistsAsync(Guid communityId, string code, Guid? exclude, CancellationToken ct) =>
        db.Buildings.AnyAsync(x => x.CommunityId == communityId && x.Code == code && (!exclude.HasValue || x.Id != exclude), ct);

    public void Add(Building item) => db.Add(item);
}
