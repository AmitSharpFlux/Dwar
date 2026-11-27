using Dwar.Organization.Api.Modules.Dashboard.Dtos;

namespace Dwar.Organization.Api.Modules.Dashboard.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto?> GetSummaryAsync(Guid organizationId, Guid? communityId, Guid userId, CancellationToken ct);
}
