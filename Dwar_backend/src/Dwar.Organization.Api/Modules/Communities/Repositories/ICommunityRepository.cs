using Dwar.Organization.Api.Modules.Communities.Entities;

namespace Dwar.Organization.Api.Modules.Communities.Repositories;

public interface ICommunityRepository
{
    Task<(IReadOnlyCollection<Community> Items, int TotalCount)> SearchAccessibleAsync(
        Guid userId,
        Guid? organizationId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<Community?> GetAccessibleAsync(Guid id, Guid userId, bool tracking, CancellationToken ct, bool includeInactive = false);
    Task<bool> OrganizationAccessibleAsync(Guid organizationId, Guid userId, CancellationToken ct);
    Task<bool> CodeExistsAsync(Guid organizationId, string code, Guid? excludingId, CancellationToken ct);
    void Add(Community community);
}
