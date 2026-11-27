using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Modules.Reports.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Reports.Controllers;

[ApiController, Route("api/reports"), Authorize(Policy = PermissionCodes.ResidentReportsView)]
public sealed class ResidentReportsController(IResidentReportService service) : ControllerBase
{
    [HttpGet("community-summary")]
    public async Task<IActionResult> Community([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct)
    {
        var x = await service.CommunityAsync(organizationId, communityId, ct);
        return x is null
            ? NotFound(
                ApiResponse<CommunityReportDto>.Fail(
                    "Community is not accessible. Check that you have a community membership with report access."
                )
            )
            : Ok(ApiResponse<CommunityReportDto>.Ok(x));
    }
}
