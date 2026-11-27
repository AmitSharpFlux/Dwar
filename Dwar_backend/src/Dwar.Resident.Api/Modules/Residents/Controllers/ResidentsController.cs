using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Modules.Residents.Dtos;
using Dwar.Resident.Api.Modules.Residents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Residents.Controllers;

[ApiController, Route("api/residents"), Authorize]
public sealed class ResidentsController(IResidentService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PermissionCodes.ResidentsView)]
    public async Task<ActionResult<ApiResponse<PagedResult<ResidentDto>>>> Search(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) =>
        Ok(
            ApiResponse<PagedResult<ResidentDto>>.Ok(
                await service.SearchAsync(organizationId, communityId, search, page, pageSize, CanSeeContact(), ct)
            )
        );

    [HttpGet("{id:guid}"), Authorize(Policy = PermissionCodes.ResidentsView)]
    public async Task<IActionResult> Get(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct)
    {
        var x = await service.GetAsync(id, organizationId, communityId, CanSeeContact(), ct);
        return x is null ? NotFound() : Ok(ApiResponse<ResidentDto>.Ok(x));
    }

    [HttpPost, Authorize(Policy = PermissionCodes.ResidentsCreate)]
    public async Task<IActionResult> Create(ResidentCreateRequest r, CancellationToken ct)
    {
        var x = await service.CreateAsync(r, Actor(), ct);
        return x is null
            ? BadRequest(ApiResponse<ResidentDto>.Fail("Invalid resident or scope."))
            : StatusCode(201, ApiResponse<ResidentDto>.Ok(x));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = PermissionCodes.ResidentsUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        ResidentUpdateRequest r,
        CancellationToken ct
    )
    {
        var x = await service.UpdateAsync(id, organizationId, communityId, r, Actor(), ct);
        return x is null ? NotFound() : Ok(ApiResponse<ResidentDto>.Ok(x));
    }

    [HttpPost("{id:guid}/approve"), Authorize(Policy = PermissionCodes.ResidentsApprove)]
    public Task<IActionResult> Approve(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        Transition(id, organizationId, communityId, "APPROVE", null, ct);

    [HttpPost("{id:guid}/reject"), Authorize(Policy = PermissionCodes.ResidentsReject)]
    public Task<IActionResult> Reject(
        Guid id,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        RejectResidentRequest r,
        CancellationToken ct
    ) => Transition(id, organizationId, communityId, "REJECT", r.Reason, ct);

    [HttpPost("{id:guid}/resubmit"), Authorize(Policy = PermissionCodes.ResidentsResubmit)]
    public Task<IActionResult> Resubmit(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        Transition(id, organizationId, communityId, "RESUBMIT", null, ct);

    [HttpDelete("{id:guid}"), Authorize(Policy = PermissionCodes.ResidentsDeactivate)]
    public Task<IActionResult> Deactivate(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        Transition(id, organizationId, communityId, "DEACTIVATE", null, ct);

    [HttpPost("{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.ResidentsReactivate)]
    public Task<IActionResult> Reactivate(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        Transition(id, organizationId, communityId, "REACTIVATE", null, ct);

    [HttpGet("{id:guid}/units"), Authorize(Policy = PermissionCodes.ResidentsView)]
    public async Task<IActionResult> Units(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyCollection<AssignmentDto>>.Ok(await service.AssignmentsAsync(id, organizationId, communityId, ct)));

    [HttpPost("{id:guid}/units"), Authorize(Policy = PermissionCodes.ResidentsAssignUnit)]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        AssignmentRequest r,
        CancellationToken ct
    )
    {
        var x = await service.AssignAsync(id, organizationId, communityId, r, Actor(), ct);
        return x is null ? BadRequest(ApiResponse<AssignmentDto>.Fail("Assignment is invalid.")) : Ok(ApiResponse<AssignmentDto>.Ok(x));
    }

    [HttpDelete("{id:guid}/units/{assignmentId:guid}"), Authorize(Policy = PermissionCodes.ResidentsRemoveUnit)]
    public async Task<IActionResult> Remove(
        Guid id,
        Guid assignmentId,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        CancellationToken ct
    ) =>
        await service.RemoveAssignmentAsync(id, assignmentId, organizationId, communityId, Actor(), ct)
            ? Ok(ApiResponse<object>.Ok(new { assignmentId }))
            : NotFound();

    private async Task<IActionResult> Transition(Guid id, Guid o, Guid c, string action, string? reason, CancellationToken ct) =>
        await service.TransitionAsync(id, o, c, action, reason, Actor(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, $"Resident {action.ToLowerInvariant()} completed."))
            : Conflict(ApiResponse<object>.Fail("Invalid status transition or scope."));

    private Guid Actor() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

    private bool CanSeeContact() => User.HasClaim("permission", PermissionCodes.ResidentsViewContact);
}
