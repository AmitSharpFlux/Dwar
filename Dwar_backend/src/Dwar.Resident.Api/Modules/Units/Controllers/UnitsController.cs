using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Modules.Units.Dtos;
using Dwar.Resident.Api.Modules.Units.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Units.Controllers;

[ApiController, Route("api/units"), Authorize]
public sealed class UnitsController(IUnitService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.UnitsView)]
    public async Task<IActionResult> Search(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery] Guid? buildingId,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default
    ) =>
        Ok(
            ApiResponse<PagedResult<UnitDto>>.Ok(
                await service.SearchAsync(organizationId, communityId, buildingId, search, page, pageSize, ct, includeInactive)
            )
        );

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.UnitsView)]
    public async Task<IActionResult> Get(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct)
    {
        var x = await service.GetAsync(id, organizationId, communityId, ct);
        return x is null
            ? NotFound(ApiResponse<UnitDto>.Fail("Unit not found, outside your scope, or the unit number already exists."))
            : Ok(ApiResponse<UnitDto>.Ok(x));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.UnitsCreate)]
    public async Task<IActionResult> Create(UnitRequest r, CancellationToken ct)
    {
        var x = await service.CreateAsync(r, Actor(), ct);
        return x is null
            ? Conflict(ApiResponse<UnitDto>.Fail("Invalid scope, lookup, building, or duplicate unit number."))
            : StatusCode(201, ApiResponse<UnitDto>.Ok(x));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.UnitsUpdate)]
    public async Task<IActionResult> Update(Guid id, UnitRequest r, CancellationToken ct)
    {
        var x = await service.UpdateAsync(id, r, Actor(), ct);
        return x is null ? NotFound() : Ok(ApiResponse<UnitDto>.Ok(x));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.UnitsDeactivate)]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        await service.DeactivateAsync(id, organizationId, communityId, Actor(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Unit deactivated."))
            : NotFound(ApiResponse<object>.Fail("Unit not found or outside your scope."));

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.UnitsDeactivate)]
    public async Task<IActionResult> Reactivate(
        Guid id,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        CancellationToken ct
    ) =>
        await service.ReactivateAsync(id, organizationId, communityId, Actor(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Unit reactivated."))
            : NotFound(ApiResponse<object>.Fail("Unit not found or outside your scope."));

    private Guid Actor() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
