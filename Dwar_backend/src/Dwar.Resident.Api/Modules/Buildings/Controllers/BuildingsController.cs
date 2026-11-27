using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Modules.Buildings.Dtos;
using Dwar.Resident.Api.Modules.Buildings.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Buildings.Controllers;

[ApiController, Route("api/buildings"), Authorize]
public sealed class BuildingsController(IBuildingService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.BuildingsView)]
    public async Task<ActionResult<ApiResponse<PagedResult<BuildingDto>>>> Search(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default
    ) =>
        Ok(
            ApiResponse<PagedResult<BuildingDto>>.Ok(
                await service.SearchAsync(organizationId, communityId, search, page, pageSize, ct, includeInactive)
            )
        );

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.BuildingsView)]
    public async Task<IActionResult> Get(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct)
    {
        var x = await service.GetAsync(id, organizationId, communityId, ct);
        return x is null ? NotFound(ApiResponse<BuildingDto>.Fail("Building not found.")) : Ok(ApiResponse<BuildingDto>.Ok(x));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.BuildingsCreate)]
    public async Task<IActionResult> Create(BuildingRequest request, CancellationToken ct)
    {
        var x = await service.CreateAsync(request, Actor(), ct);
        return x is null
            ? Conflict(ApiResponse<BuildingDto>.Fail("Invalid scope or duplicate building code."))
            : StatusCode(201, ApiResponse<BuildingDto>.Ok(x));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.BuildingsUpdate)]
    public async Task<IActionResult> Update(Guid id, BuildingRequest request, CancellationToken ct)
    {
        var x = await service.UpdateAsync(id, request, Actor(), ct);
        return x is null ? NotFound(ApiResponse<BuildingDto>.Fail("Building unavailable.")) : Ok(ApiResponse<BuildingDto>.Ok(x));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.BuildingsDeactivate)]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        await service.DeactivateAsync(id, organizationId, communityId, Actor(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Building deactivated."))
            : NotFound(ApiResponse<object>.Fail("Building not found or outside your scope."));

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.BuildingsDeactivate)]
    public async Task<IActionResult> Reactivate(
        Guid id,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        CancellationToken ct
    ) =>
        await service.ReactivateAsync(id, organizationId, communityId, Actor(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Building reactivated."))
            : NotFound(ApiResponse<object>.Fail("Building not found or outside your scope."));

    private Guid Actor() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
