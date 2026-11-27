using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Common.Authorization;
using Dwar.Organization.Api.Modules.Organizations.Dtos;
using Dwar.Organization.Api.Modules.Organizations.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Organization.Api.Modules.Organizations.Controllers;

[ApiController, Route("api/organizations"), Authorize]
public sealed class OrganizationsController(IOrganizationService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.OrganizationsView)]
    public async Task<ActionResult<ApiResponse<PagedResult<OrganizationDto>>>> Search(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default
    ) => Ok(ApiResponse<PagedResult<OrganizationDto>>.Ok(await service.SearchAsync(UserId(), search, page, pageSize, ct, includeInactive)));

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.OrganizationsView)]
    public async Task<ActionResult<ApiResponse<OrganizationDto>>> Get(Guid id, CancellationToken ct)
    {
        var result = await service.GetAsync(id, UserId(), ct);
        return result is null
            ? NotFound(ApiResponse<OrganizationDto>.Fail("Organization not found."))
            : Ok(ApiResponse<OrganizationDto>.Ok(result));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.OrganizationsCreate)]
    public async Task<ActionResult<ApiResponse<OrganizationDto>>> Create(OrganizationCreateDto request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, UserId(), ct);
        return result is null
            ? Conflict(ApiResponse<OrganizationDto>.Fail("The organization code already exists or the request is invalid."))
            : CreatedAtAction(nameof(Get), new { id = result.Id }, ApiResponse<OrganizationDto>.Ok(result, "Organization created."));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.OrganizationsUpdate)]
    public async Task<ActionResult<ApiResponse<OrganizationDto>>> Update(Guid id, OrganizationUpdateDto request, CancellationToken ct)
    {
        var result = await service.UpdateAsync(id, request, UserId(), ct);
        return result is null
            ? NotFound(ApiResponse<OrganizationDto>.Fail("Organization not found or the code is unavailable."))
            : Ok(ApiResponse<OrganizationDto>.Ok(result, "Organization updated."));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.OrganizationsDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Deactivate(Guid id, CancellationToken ct) =>
        await service.DeactivateAsync(id, UserId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Organization deactivated."))
            : NotFound(ApiResponse<object>.Fail("Organization not found."));

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.OrganizationsDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Reactivate(Guid id, CancellationToken ct) =>
        await service.ReactivateAsync(id, UserId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Organization reactivated."))
            : NotFound(ApiResponse<object>.Fail("Organization not found."));

    private Guid UserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
