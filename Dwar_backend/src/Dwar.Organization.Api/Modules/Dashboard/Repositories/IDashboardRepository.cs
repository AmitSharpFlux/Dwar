using Dwar.Organization.Api.Modules.Dashboard.Dtos;

namespace Dwar.Organization.Api.Modules.Dashboard.Repositories;

public interface IDashboardRepository
{
    Task<DashboardSummaryDto?> GetSummaryAsync(Guid organizationId, Guid? communityId, Guid userId, CancellationToken ct);
}
