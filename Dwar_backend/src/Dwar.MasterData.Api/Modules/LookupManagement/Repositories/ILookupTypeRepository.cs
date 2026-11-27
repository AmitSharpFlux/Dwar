using Dwar.MasterData.Api.Modules.LookupManagement.Entities;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Repositories;

public interface ILookupTypeRepository
{
    Task<(IReadOnlyCollection<LookupType> Items, int TotalCount)> GetPagedActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<LookupType?> GetAnyByIdAsync(Guid id, CancellationToken ct);
    Task<LookupType?> GetActiveByIdAsync(Guid id, CancellationToken ct);
    Task<LookupType?> GetActiveByCodeAsync(string code, CancellationToken ct);
    Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken ct);
    void Add(LookupType lookupType);
}
