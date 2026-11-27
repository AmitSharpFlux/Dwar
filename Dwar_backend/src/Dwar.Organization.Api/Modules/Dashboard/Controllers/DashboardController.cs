using System.Security.Claims;
using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Common.Authorization;
using Dwar.Organization.Api.Modules.Dashboard.Dtos;
using Dwar.Organization.Api.Modules.Dashboard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Organization.Api.Modules.Dashboard.Controllers;

[ApiController, Route("api/dashboard"), Authorize(Policy = PermissionCodes.OrganizationsView)]
public sealed class DashboardController(IDashboardService service) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<DashboardSummaryDto>>> Summary(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid? communityId,
        CancellationToken ct
    )
    {
        var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
            ? id
            : throw new UnauthorizedAccessException();
        var result = await service.GetSummaryAsync(organizationId, communityId, userId, ct);
        return result is null
            ? NotFound(ApiResponse<DashboardSummaryDto>.Fail("Dashboard context is not accessible."))
            : Ok(ApiResponse<DashboardSummaryDto>.Ok(result));
    }
}
