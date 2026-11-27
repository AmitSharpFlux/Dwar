using Dwar.Organization.Api.Modules.Organizations.Entities;

namespace Dwar.Organization.Api.Modules.Organizations.Repositories;

public interface IOrganizationRepository
{
    Task<(IReadOnlyCollection<OrganizationRecord> Items, int TotalCount)> SearchAccessibleAsync(
        Guid userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<OrganizationRecord?> GetAccessibleAsync(Guid id, Guid userId, bool tracking, CancellationToken ct, bool includeInactive = false);
    Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken ct);
    void Add(OrganizationRecord organization);
    void AddMembership(OrganizationMembership membership);
}
