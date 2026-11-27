using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Modules.LookupManagement.Dtos;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Services;

public interface ILookupTypeService
{
    Task<PagedResult<LookupTypeDto>> GetPagedAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<LookupTypeDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<LookupTypeDto?> CreateAsync(LookupTypeCreateDto request, Guid? actorId, CancellationToken ct);
    Task<LookupTypeDto?> UpdateAsync(Guid id, LookupTypeUpdateDto request, Guid? actorId, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid? actorId, CancellationToken ct);
    Task<bool> ReactivateAsync(Guid id, Guid? actorId, CancellationToken ct);
}
