using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Repositories;

public sealed class LookupValueRepository(MasterDataDbContext dbContext) : ILookupValueRepository
{
    public async Task<(IReadOnlyCollection<LookupValue> Items, int TotalCount)> GetPagedActiveAsync(
        Guid? lookupTypeId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var query = BuildActiveQuery(lookupTypeId, search, includeInactive);
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Label)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, totalCount);
    }

    internal IQueryable<LookupValue> BuildActiveQuery(Guid? lookupTypeId, string? search, bool includeInactive = false)
    {
        var query = dbContext.LookupValues.AsNoTracking().Where(x => includeInactive || (x.IsActive && x.LookupType.IsActive));
        if (lookupTypeId.HasValue)
            query = query.Where(x => x.LookupTypeId == lookupTypeId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Label, pattern));
        }
        return query;
    }

    public Task<LookupValue?> GetAnyByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.LookupValues.SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<LookupValue?> GetActiveByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.LookupValues.SingleOrDefaultAsync(x => x.Id == id && x.IsActive && x.LookupType.IsActive, ct);

    public Task<bool> CodeExistsAsync(Guid lookupTypeId, string code, Guid? excludingId, CancellationToken ct) =>
        dbContext.LookupValues.AnyAsync(
            x => x.LookupTypeId == lookupTypeId && x.Code == code && (!excludingId.HasValue || x.Id != excludingId.Value),
            ct
        );

    public async Task<(IReadOnlyCollection<LookupValue> Items, int TotalCount)> SearchActiveByTypeCodeAsync(
        string lookupTypeCode,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = dbContext
            .LookupValues.AsNoTracking()
            .Where(x => x.IsActive && x.LookupType.IsActive && x.LookupType.Code == lookupTypeCode);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Label, pattern));
        }
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Label)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, totalCount);
    }

    public void Add(LookupValue lookupValue) => dbContext.LookupValues.Add(lookupValue);
}
