using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Buildings.Dtos;

namespace Dwar.Resident.Api.Modules.Buildings.Services;

public interface IBuildingService
{
    Task<PagedResult<BuildingDto>> SearchAsync(
        Guid organizationId,
        Guid communityId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<BuildingDto?> GetAsync(Guid id, Guid organizationId, Guid communityId, CancellationToken ct);
    Task<BuildingDto?> CreateAsync(BuildingRequest request, Guid actor, CancellationToken ct);
    Task<BuildingDto?> UpdateAsync(Guid id, BuildingRequest request, Guid actor, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid organizationId, Guid communityId, Guid actor, CancellationToken ct);
    Task<bool> ReactivateAsync(Guid id, Guid organizationId, Guid communityId, Guid actor, CancellationToken ct);
}
