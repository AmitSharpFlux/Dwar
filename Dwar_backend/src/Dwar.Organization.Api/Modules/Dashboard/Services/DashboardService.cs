using Dwar.Organization.Api.Modules.Dashboard.Dtos;
using Dwar.Organization.Api.Modules.Dashboard.Repositories;

namespace Dwar.Organization.Api.Modules.Dashboard.Services;

public sealed class DashboardService(IDashboardRepository repository) : IDashboardService
{
    public Task<DashboardSummaryDto?> GetSummaryAsync(Guid organizationId, Guid? communityId, Guid userId, CancellationToken ct) =>
        repository.GetSummaryAsync(organizationId, communityId, userId, ct);
}
