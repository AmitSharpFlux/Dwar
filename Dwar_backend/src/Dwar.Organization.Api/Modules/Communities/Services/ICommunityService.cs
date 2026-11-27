using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Modules.Communities.Dtos;

namespace Dwar.Organization.Api.Modules.Communities.Services;

public interface ICommunityService
{
    Task<PagedResult<CommunityDto>> SearchAsync(
        Guid userId,
        Guid? organizationId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<CommunityDto?> GetAsync(Guid id, Guid userId, CancellationToken ct);
    Task<CommunityDto?> CreateAsync(CommunityCreateDto request, Guid userId, CancellationToken ct);
    Task<CommunityDto?> UpdateAsync(Guid id, CommunityUpdateDto request, Guid userId, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid userId, CancellationToken ct);
    Task<bool> ReactivateAsync(Guid id, Guid userId, CancellationToken ct);
}
