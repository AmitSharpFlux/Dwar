using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Repositories;

public sealed class LookupTypeRepository(MasterDataDbContext dbContext) : ILookupTypeRepository
{
    public async Task<(IReadOnlyCollection<LookupType> Items, int TotalCount)> GetPagedActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var query = BuildActiveQuery(search, includeInactive);
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Code)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, totalCount);
    }

    internal IQueryable<LookupType> BuildActiveQuery(string? search, bool includeInactive = false)
    {
        var query = dbContext.LookupTypes.AsNoTracking().Where(x => includeInactive || x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
        }
        return query;
    }

    public Task<LookupType?> GetAnyByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.LookupTypes.SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<LookupType?> GetActiveByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.LookupTypes.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);

    public Task<LookupType?> GetActiveByCodeAsync(string code, CancellationToken ct) =>
        dbContext.LookupTypes.AsNoTracking().SingleOrDefaultAsync(x => x.Code == code && x.IsActive, ct);

    public Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct) => dbContext.LookupTypes.AnyAsync(x => x.Id == id && x.IsActive, ct);

    public Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken ct) =>
        dbContext.LookupTypes.AnyAsync(x => x.Code == code && (!excludingId.HasValue || x.Id != excludingId.Value), ct);

    public void Add(LookupType lookupType) => dbContext.LookupTypes.Add(lookupType);
}
