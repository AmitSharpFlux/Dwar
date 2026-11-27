using System.Security.Claims;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Modules.Residents.Dtos;
using Dwar.Resident.Api.Modules.Residents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Residents.Controllers;

[ApiController, Route("api/me"), Authorize]
public sealed class MyResidentController(IResidentService service) : ControllerBase
{
    [HttpPost("registration"), Authorize(Policy = PermissionCodes.ResidentsCreate)]
    public async Task<IActionResult> Register(ResidentCreateRequest request, CancellationToken ct)
    {
        request.UserId = UserId();
        var x = await service.CreateAsync(request, UserId(), ct);
        return x is null
            ? BadRequest(ApiResponse<ResidentDto>.Fail("Registration is invalid."))
            : StatusCode(201, ApiResponse<ResidentDto>.Ok(x));
    }

    [HttpPut("resident-profile"), Authorize(Policy = PermissionCodes.ResidentsUpdate)]
    public async Task<IActionResult> Update(ResidentUpdateRequest request, CancellationToken ct)
    {
        var current = await service.MyProfileAsync(UserId(), ct);
        if (current is null)
            return NotFound();
        var x = await service.UpdateAsync(current.Id, current.OrganizationId, current.CommunityId, request, UserId(), ct);
        return x is null ? BadRequest() : Ok(ApiResponse<ResidentDto>.Ok(x));
    }

    [HttpGet("resident-profile")]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        var x = await service.MyProfileAsync(UserId(), ct);
        return x is null ? NotFound() : Ok(ApiResponse<ResidentDto>.Ok(x));
    }

    [HttpGet("units")]
    public async Task<IActionResult> Units(CancellationToken ct)
    {
        var p = await service.MyProfileAsync(UserId(), ct);
        return p is null
            ? NotFound()
            : Ok(
                ApiResponse<IReadOnlyCollection<AssignmentDto>>.Ok(
                    await service.AssignmentsAsync(p.Id, p.OrganizationId, p.CommunityId, ct)
                )
            );
    }

    [HttpGet("registration-status")]
    public async Task<IActionResult> Status(CancellationToken ct)
    {
        var p = await service.MyProfileAsync(UserId(), ct);
        return p is null ? NotFound() : Ok(ApiResponse<object>.Ok(new { p.ApprovalStatus }));
    }

    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
