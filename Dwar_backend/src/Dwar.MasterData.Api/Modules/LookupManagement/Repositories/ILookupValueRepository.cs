using Dwar.MasterData.Api.Modules.LookupManagement.Entities;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Repositories;

public interface ILookupValueRepository
{
    Task<(IReadOnlyCollection<LookupValue> Items, int TotalCount)> GetPagedActiveAsync(
        Guid? lookupTypeId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<LookupValue?> GetAnyByIdAsync(Guid id, CancellationToken ct);
    Task<LookupValue?> GetActiveByIdAsync(Guid id, CancellationToken ct);
    Task<bool> CodeExistsAsync(Guid lookupTypeId, string code, Guid? excludingId, CancellationToken ct);
    Task<(IReadOnlyCollection<LookupValue> Items, int TotalCount)> SearchActiveByTypeCodeAsync(
        string lookupTypeCode,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    );
    void Add(LookupValue lookupValue);
}
