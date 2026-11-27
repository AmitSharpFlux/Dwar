using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Common.Authorization;
using Dwar.MasterData.Api.Modules.LookupManagement.Dtos;
using Dwar.MasterData.Api.Modules.LookupManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Controllers;

[ApiController, Route("api/lookup-values"), Authorize]
public sealed class LookupValuesController(ILookupValueService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.LookupValuesView)]
    public async Task<ActionResult<ApiResponse<PagedResult<LookupValueDto>>>> GetPaged(
        [FromQuery] Guid? lookupTypeId,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default
    )
    {
        var result = await service.GetPagedAsync(lookupTypeId, search, page, pageSize, ct, includeInactive);
        return Ok(ApiResponse<PagedResult<LookupValueDto>>.Ok(result));
    }

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.LookupValuesView)]
    public async Task<ActionResult<ApiResponse<LookupValueDto>>> GetById(Guid id, CancellationToken ct)
    {
        var result = await service.GetByIdAsync(id, ct);
        return result is null
            ? NotFound(ApiResponse<LookupValueDto>.Fail("Lookup value not found."))
            : Ok(ApiResponse<LookupValueDto>.Ok(result));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.LookupValuesCreate)]
    public async Task<ActionResult<ApiResponse<LookupValueDto>>> Create(LookupValueCreateDto request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ActorId(), ct);
        if (result is null)
            return Conflict(
                ApiResponse<LookupValueDto>.Fail(
                    "The lookup type is inactive/missing, the value code already exists, or the request is invalid."
                )
            );
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<LookupValueDto>.Ok(result, "Lookup value created."));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.LookupValuesUpdate)]
    public async Task<ActionResult<ApiResponse<LookupValueDto>>> Update(Guid id, LookupValueUpdateDto request, CancellationToken ct)
    {
        if (await service.GetByIdAsync(id, ct) is null)
            return NotFound(ApiResponse<LookupValueDto>.Fail("Lookup value not found."));
        var result = await service.UpdateAsync(id, request, ActorId(), ct);
        return result is null
            ? Conflict(
                ApiResponse<LookupValueDto>.Fail(
                    "The lookup type is inactive/missing, the value code already exists, or the request is invalid."
                )
            )
            : Ok(ApiResponse<LookupValueDto>.Ok(result, "Lookup value updated."));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.LookupValuesDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Deactivate(Guid id, CancellationToken ct)
    {
        var success = await service.DeactivateAsync(id, ActorId(), ct);
        return success
            ? Ok(ApiResponse<object>.Ok(new { id }, "Lookup value deactivated."))
            : NotFound(ApiResponse<object>.Fail("Lookup value not found."));
    }

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.LookupValuesDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Reactivate(Guid id, CancellationToken ct) =>
        await service.ReactivateAsync(id, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Lookup value reactivated."))
            : NotFound(ApiResponse<object>.Fail("Lookup value not found."));

    private Guid? ActorId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
