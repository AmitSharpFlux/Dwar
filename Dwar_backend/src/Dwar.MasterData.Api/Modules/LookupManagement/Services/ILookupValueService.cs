using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Modules.LookupManagement.Dtos;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Services;

public interface ILookupValueService
{
    Task<PagedResult<LookupValueDto>> GetPagedAsync(
        Guid? lookupTypeId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<LookupValueDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<LookupValueDto?> CreateAsync(LookupValueCreateDto request, Guid? actorId, CancellationToken ct);
    Task<LookupValueDto?> UpdateAsync(Guid id, LookupValueUpdateDto request, Guid? actorId, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid? actorId, CancellationToken ct);
    Task<bool> ReactivateAsync(Guid id, Guid? actorId, CancellationToken ct);
}
