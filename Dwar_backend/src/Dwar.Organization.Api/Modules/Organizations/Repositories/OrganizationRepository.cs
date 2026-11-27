using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Modules.Organizations.Repositories;

public sealed class OrganizationRepository(OrganizationDbContext dbContext) : IOrganizationRepository
{
    public async Task<(IReadOnlyCollection<OrganizationRecord> Items, int TotalCount)> SearchAccessibleAsync(
        Guid userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var query = dbContext
            .Organizations.AsNoTracking()
            .Where(x =>
                (includeInactive || x.IsActive)
                && x.Memberships.Any(m =>
                    m.UserId == userId
                    && m.IsActive
                    && (m.RoleId == Guid.Empty || m.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002"))
                )
            );
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
        }
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Code)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<OrganizationRecord?> GetAccessibleAsync(
        Guid id,
        Guid userId,
        bool tracking,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var query = tracking ? dbContext.Organizations.AsQueryable() : dbContext.Organizations.AsNoTracking();
        return query.SingleOrDefaultAsync(
            x =>
                x.Id == id
                && (includeInactive || x.IsActive)
                && x.Memberships.Any(m =>
                    m.UserId == userId
                    && m.IsActive
                    && (m.RoleId == Guid.Empty || m.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002"))
                ),
            ct
        );
    }

    public Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken ct) =>
        dbContext.Organizations.AnyAsync(x => x.Code == code && (!excludingId.HasValue || x.Id != excludingId), ct);

    public void Add(OrganizationRecord organization) => dbContext.Organizations.Add(organization);

    public void AddMembership(OrganizationMembership membership) => dbContext.OrganizationMemberships.Add(membership);
}
