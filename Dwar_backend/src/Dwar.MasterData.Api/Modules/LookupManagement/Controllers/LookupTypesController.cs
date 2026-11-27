using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Common.Authorization;
using Dwar.MasterData.Api.Modules.LookupManagement.Dtos;
using Dwar.MasterData.Api.Modules.LookupManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Controllers;

[ApiController, Route("api/lookup-types"), Authorize]
public sealed class LookupTypesController(ILookupTypeService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.LookupTypesView)]
    public async Task<ActionResult<ApiResponse<PagedResult<LookupTypeDto>>>> GetPaged(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default
    )
    {
        var result = await service.GetPagedAsync(search, page, pageSize, ct, includeInactive);
        return Ok(ApiResponse<PagedResult<LookupTypeDto>>.Ok(result));
    }

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.LookupTypesView)]
    public async Task<ActionResult<ApiResponse<LookupTypeDto>>> GetById(Guid id, CancellationToken ct)
    {
        var result = await service.GetByIdAsync(id, ct);
        return result is null
            ? NotFound(ApiResponse<LookupTypeDto>.Fail("Lookup type not found."))
            : Ok(ApiResponse<LookupTypeDto>.Ok(result));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.LookupTypesCreate)]
    public async Task<ActionResult<ApiResponse<LookupTypeDto>>> Create(LookupTypeCreateDto request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ActorId(), ct);
        if (result is null)
            return Conflict(ApiResponse<LookupTypeDto>.Fail("The lookup type code already exists or the request is invalid."));
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<LookupTypeDto>.Ok(result, "Lookup type created."));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.LookupTypesUpdate)]
    public async Task<ActionResult<ApiResponse<LookupTypeDto>>> Update(Guid id, LookupTypeUpdateDto request, CancellationToken ct)
    {
        if (await service.GetByIdAsync(id, ct) is null)
            return NotFound(ApiResponse<LookupTypeDto>.Fail("Lookup type not found."));
        var result = await service.UpdateAsync(id, request, ActorId(), ct);
        return result is null
            ? Conflict(ApiResponse<LookupTypeDto>.Fail("The lookup type code already exists or the request is invalid."))
            : Ok(ApiResponse<LookupTypeDto>.Ok(result, "Lookup type updated."));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.LookupTypesDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Deactivate(Guid id, CancellationToken ct)
    {
        var success = await service.DeactivateAsync(id, ActorId(), ct);
        return success
            ? Ok(ApiResponse<object>.Ok(new { id }, "Lookup type deactivated."))
            : NotFound(ApiResponse<object>.Fail("Lookup type not found."));
    }

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.LookupTypesDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Reactivate(Guid id, CancellationToken ct) =>
        await service.ReactivateAsync(id, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Lookup type reactivated."))
            : NotFound(ApiResponse<object>.Fail("Lookup type not found."));

    private Guid? ActorId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
