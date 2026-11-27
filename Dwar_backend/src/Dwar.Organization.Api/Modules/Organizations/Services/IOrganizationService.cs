using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Modules.Organizations.Dtos;

namespace Dwar.Organization.Api.Modules.Organizations.Services;

public interface IOrganizationService
{
    Task<PagedResult<OrganizationDto>> SearchAsync(
        Guid userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<OrganizationDto?> GetAsync(Guid id, Guid userId, CancellationToken ct);
    Task<OrganizationDto?> CreateAsync(OrganizationCreateDto request, Guid userId, CancellationToken ct);
    Task<OrganizationDto?> UpdateAsync(Guid id, OrganizationUpdateDto request, Guid userId, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid userId, CancellationToken ct);
    Task<bool> ReactivateAsync(Guid id, Guid userId, CancellationToken ct);
}
