using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Roles.Dtos;
using Dwar.Identity.Api.Modules.Roles.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Identity.Api.Modules.Roles.Controllers;

[ApiController, Route("api/roles")]
public sealed class RolesController(IRoleService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = "USERS_VIEW")]
    public async Task<ActionResult<ApiResponse<PagedResult<RoleDto>>>> List(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        CancellationToken ct = default
    ) => Ok(ApiResponse<PagedResult<RoleDto>>.Ok(await service.SearchAsync(search, page, pageSize, ct)));

    [HttpGet("{id:guid}"), Authorize(Policy = "USERS_VIEW")]
    public async Task<ActionResult<ApiResponse<RoleDetailDto>>> GetById(Guid id, CancellationToken ct)
    {
        var result = await service.GetByIdAsync(id, ct);
        return result is null ? NotFound(ApiResponse<RoleDetailDto>.Fail("Role not found.")) : Ok(ApiResponse<RoleDetailDto>.Ok(result));
    }

    [HttpPost, Authorize(Policy = "USERS_CREATE")]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Create(RoleCreateDto request, CancellationToken ct)
    {
        var x = await service.CreateAsync(request, ActorId(), ct);
        return x is null
            ? Conflict(ApiResponse<RoleDto>.Fail("Role name already exists or is invalid."))
            : StatusCode(201, ApiResponse<RoleDto>.Ok(x, "Role created."));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = "USERS_UPDATE")]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Update(Guid id, RoleUpdateDto request, CancellationToken ct)
    {
        var x = await service.UpdateAsync(id, request, ActorId(), ct);
        return x is null
            ? Conflict(ApiResponse<RoleDto>.Fail("Role not found, duplicate, or invalid."))
            : Ok(ApiResponse<RoleDto>.Ok(x, "Role updated."));
    }

    [HttpDelete("{id:guid}"), Authorize(Policy = "USERS_DEACTIVATE")]
    public async Task<ActionResult<ApiResponse<object>>> Deactivate(Guid id, CancellationToken ct) =>
        await service.DeactivateAsync(id, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { id }, "Role deactivated."))
            : NotFound(ApiResponse<object>.Fail("Active role not found."));

    [HttpGet("{id:guid}/permissions"), Authorize(Policy = "USERS_VIEW")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<RolePermissionDto>>>> Permissions(Guid id, CancellationToken ct)
    {
        var x = await service.GetPermissionsAsync(id, ct);
        return x is null
            ? NotFound(ApiResponse<IReadOnlyCollection<RolePermissionDto>>.Fail("Role not found."))
            : Ok(ApiResponse<IReadOnlyCollection<RolePermissionDto>>.Ok(x));
    }

    /// <summary>
    /// Permission codes of a role, for authorization checks made by other services on behalf of the signed-in user
    /// (community-scoped access). Any authenticated user may read codes only; names and role management stay behind USERS_VIEW.
    /// </summary>
    [HttpGet("{id:guid}/permission-codes"), Authorize]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<PermissionCodeDto>>>> PermissionCodes(Guid id, CancellationToken ct)
    {
        var x = await service.GetPermissionsAsync(id, ct);
        return x is null
            ? NotFound(ApiResponse<IReadOnlyCollection<PermissionCodeDto>>.Fail("Role not found."))
            : Ok(ApiResponse<IReadOnlyCollection<PermissionCodeDto>>.Ok(x.Select(p => new PermissionCodeDto(p.Code)).ToArray()));
    }

    public sealed record PermissionCodeDto(string Code);

    [HttpPost("{id:guid}/permissions"), Authorize(Policy = "USERS_CREATE")]
    public async Task<ActionResult<ApiResponse<object>>> AssignPermission(
        Guid id,
        RolePermissionAssignmentDto request,
        CancellationToken ct
    ) =>
        await service.AssignPermissionAsync(id, request.PermissionId!.Value, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { roleId = id, permissionId = request.PermissionId }, "Permission assigned."))
            : NotFound(ApiResponse<object>.Fail("Active role or permission not found."));

    [HttpDelete("{id:guid}/permissions/{permissionId:guid}"), Authorize(Policy = "USERS_UPDATE")]
    public async Task<ActionResult<ApiResponse<object>>> RemovePermission(Guid id, Guid permissionId, CancellationToken ct) =>
        await service.RemovePermissionAsync(id, permissionId, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { roleId = id, permissionId }, "Permission removed."))
            : NotFound(ApiResponse<object>.Fail("Active role permission assignment not found."));

    private Guid? ActorId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
