using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Common.Authorization;
using Dwar.Organization.Api.Modules.Communities.Dtos;
using Dwar.Organization.Api.Modules.Communities.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Organization.Api.Modules.Communities.Controllers;

[ApiController, Route("api/communities"), Authorize]
public sealed class CommunitiesController(ICommunityService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.CommunitiesView)]
    public async Task<ActionResult<ApiResponse<PagedResult<CommunityDto>>>> Search(
        [FromQuery] Guid? organizationId,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default
    ) =>
        Ok(
            ApiResponse<PagedResult<CommunityDto>>.Ok(
                await service.SearchAsync(UserId(), organizationId, search, page, pageSize, ct, includeInactive)
            )
        );

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.CommunitiesView)]
    public async Task<ActionResult<ApiResponse<CommunityDto>>> Get(Guid id, CancellationToken ct)
    {
        var result = await service.GetAsync(id, UserId(), ct);
        return result is null ? NotFound(ApiResponse<CommunityDto>.Fail("Community not found.")) : Ok(ApiResponse<CommunityDto>.Ok(result));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.CommunitiesCreate)]
    public async Task<ActionResult<ApiResponse<CommunityDto>>> Create(CommunityCreateDto request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, UserId(), ct);
        return result is null
            ? Conflict(
                ApiResponse<CommunityDto>.Fail(
                    "The organization is inaccessible, the community code already exists, or the request is invalid."
                )
            )
            : CreatedAtAction(nameof(Get), new { id = result.Id }, ApiResponse<CommunityDto>.Ok(result, "Community created."));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.CommunitiesUpdate)]
    public async Task<ActionResult<ApiResponse<CommunityDto>>> Update(Guid id, CommunityUpdateDto request, CancellationToken ct)
    {
        var result = await service.UpdateAsync(id, request, UserId(), ct);
        return result is null
            ? NotFound(ApiResponse<CommunityDto>.Fail("Community not found, inaccessible, or code unavailable."))
            : Ok(ApiResponse<CommunityDto>.Ok(result, "Community updated."));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.CommunitiesDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Deactivate(Guid id, CancellationToken ct) =>
        await service.DeactivateAsync(id, UserId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Community deactivated."))
            : NotFound(ApiResponse<object>.Fail("Community not found."));

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.CommunitiesDeactivate)]
    public async Task<ActionResult<ApiResponse<object>>> Reactivate(Guid id, CancellationToken ct) =>
        await service.ReactivateAsync(id, UserId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Community reactivated."))
            : NotFound(ApiResponse<object>.Fail("Community not found."));

    private Guid UserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
            ? id
            : throw new UnauthorizedAccessException();
}
