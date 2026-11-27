using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Communities.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Modules.Communities.Repositories;

public sealed class CommunityRepository(OrganizationDbContext db) : ICommunityRepository
{
    public async Task<(IReadOnlyCollection<Community> Items, int TotalCount)> SearchAccessibleAsync(
        Guid userId,
        Guid? organizationId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var query = db
            .Communities.AsNoTracking()
            .Include(x => x.Organization)
            .Where(x =>
                (includeInactive || x.IsActive)
                && x.Organization.IsActive
                && x.Organization.Memberships.Any(m =>
                    m.UserId == userId
                    && m.IsActive
                    && (m.RoleId == Guid.Empty || m.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002"))
                )
            );
        if (organizationId.HasValue)
            query = query.Where(x => x.OrganizationId == organizationId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
        }
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.Organization.Name)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Code)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<Community?> GetAccessibleAsync(Guid id, Guid userId, bool tracking, CancellationToken ct, bool includeInactive = false)
    {
        var query = tracking ? db.Communities.AsQueryable() : db.Communities.AsNoTracking();
        return query
            .Include(x => x.Organization)
            .SingleOrDefaultAsync(
                x =>
                    x.Id == id
                    && (includeInactive || x.IsActive)
                    && x.Organization.IsActive
                    && x.Organization.Memberships.Any(m =>
                        m.UserId == userId
                        && m.IsActive
                        && (m.RoleId == Guid.Empty || m.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002"))
                    ),
                ct
            );
    }

    public Task<bool> OrganizationAccessibleAsync(Guid organizationId, Guid userId, CancellationToken ct) =>
        db.Organizations.AnyAsync(
            x =>
                x.Id == organizationId
                && x.IsActive
                && x.Memberships.Any(m =>
                    m.UserId == userId
                    && m.IsActive
                    && (m.RoleId == Guid.Empty || m.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002"))
                ),
            ct
        );

    public Task<bool> CodeExistsAsync(Guid organizationId, string code, Guid? excludingId, CancellationToken ct) =>
        db.Communities.AnyAsync(
            x => x.OrganizationId == organizationId && x.Code == code && (!excludingId.HasValue || x.Id != excludingId.Value),
            ct
        );

    public void Add(Community community) => db.Communities.Add(community);
}
