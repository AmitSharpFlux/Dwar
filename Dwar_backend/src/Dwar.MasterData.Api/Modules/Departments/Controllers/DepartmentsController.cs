using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Common.Authorization;
using Dwar.MasterData.Api.Modules.Departments.Dtos;
using Dwar.MasterData.Api.Modules.Departments.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.MasterData.Api.Modules.Departments.Controllers;

[ApiController, Route("api/departments"), Authorize]
public sealed class DepartmentsController(IDepartmentService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.DepartmentsView)]
    public async Task<ActionResult<ApiResponse<PagedResult<DepartmentDto>>>> GetPaged(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default
    )
    {
        var result = await service.GetPagedAsync(search, page, pageSize, ct, includeInactive);
        return Ok(ApiResponse<PagedResult<DepartmentDto>>.Ok(result));
    }

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.DepartmentsView)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> GetById(Guid id, CancellationToken ct)
    {
        var result = await service.GetByIdAsync(id, ct);
        return result is null
            ? NotFound(ApiResponse<DepartmentDto>.Fail("Department not found."))
            : Ok(ApiResponse<DepartmentDto>.Ok(result));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.DepartmentsCreate)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> Create(DepartmentCreateDto request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ActorId(), ct);
        if (result is null)
            return Conflict(ApiResponse<DepartmentDto>.Fail("The department code already exists or the request is invalid."));
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<DepartmentDto>.Ok(result, "Department created."));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.DepartmentsUpdate)]
    public async Task<ActionResult<ApiResponse<DepartmentDto>>> Update(Guid id, DepartmentUpdateDto request, CancellationToken ct)
    {
        if (await service.GetByIdAsync(id, ct) is null)
            return NotFound(ApiResponse<DepartmentDto>.Fail("Department not found."));
        var result = await service.UpdateAsync(id, request, ActorId(), ct);
        return result is null
            ? Conflict(ApiResponse<DepartmentDto>.Fail("The department code already exists or the request is invalid."))
            : Ok(ApiResponse<DepartmentDto>.Ok(result, "Department updated."));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.DepartmentsDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Deactivate(Guid id, CancellationToken ct)
    {
        var success = await service.DeactivateAsync(id, ActorId(), ct);
        return success
            ? Ok(ApiResponse<object>.Ok(new { id }, "Department deactivated."))
            : NotFound(ApiResponse<object>.Fail("Department not found."));
    }

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.DepartmentsDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Reactivate(Guid id, CancellationToken ct) =>
        await service.ReactivateAsync(id, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Department reactivated."))
            : NotFound(ApiResponse<object>.Fail("Department not found."));

    private Guid? ActorId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
