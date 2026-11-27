using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Departments.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Modules.Departments.Repositories;

public sealed class DepartmentRepository(MasterDataDbContext dbContext) : IDepartmentRepository
{
    public async Task<(IReadOnlyCollection<Department> Items, int TotalCount)> GetPagedActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = BuildActiveQuery(search);
        return await PageAsync(query, page, pageSize, ct);
    }

    public async Task<(IReadOnlyCollection<Department> Items, int TotalCount)> GetPagedAsync(
        string? search,
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken ct
    ) => await PageAsync(BuildActiveQuery(search, includeInactive), page, pageSize, ct);

    public Task<Department?> GetAnyByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Departments.SingleOrDefaultAsync(x => x.Id == id, ct);

    internal IQueryable<Department> BuildActiveQuery(string? search, bool includeInactive = false)
    {
        var query = dbContext.Departments.AsNoTracking().Where(x => includeInactive || x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Code, pattern) || EF.Functions.ILike(x.Name, pattern));
        }
        return query;
    }

    public Task<Department?> GetActiveByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Departments.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);

    public Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken ct) =>
        dbContext.Departments.AnyAsync(x => x.Code == code && (!excludingId.HasValue || x.Id != excludingId.Value), ct);

    public async Task<(IReadOnlyCollection<Department> Items, int TotalCount)> SearchActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = dbContext.Departments.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern));
        }
        return await PageAsync(query, page, pageSize, ct);
    }

    public void Add(Department department) => dbContext.Departments.Add(department);

    private static async Task<(IReadOnlyCollection<Department> Items, int TotalCount)> PageAsync(
        IQueryable<Department> query,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, totalCount);
    }
}
