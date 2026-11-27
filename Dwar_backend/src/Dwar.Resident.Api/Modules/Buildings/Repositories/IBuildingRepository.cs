using Dwar.Resident.Api.Modules.Buildings.Entities;

namespace Dwar.Resident.Api.Modules.Buildings.Repositories;

public interface IBuildingRepository
{
    Task<(IReadOnlyCollection<Building>, int)> SearchAsync(
        Guid organizationId,
        Guid communityId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<Building?> GetAsync(
        Guid id,
        Guid organizationId,
        Guid communityId,
        bool tracking,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<bool> CodeExistsAsync(Guid communityId, string code, Guid? exclude, CancellationToken ct);
    void Add(Building item);
}
