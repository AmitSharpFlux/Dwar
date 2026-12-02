using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Auth.Dtos;
using Dwar.Identity.Api.Modules.Auth.Services;
using Dwar.Identity.Api.Modules.Users.Dtos;
using Dwar.Identity.Api.Modules.Users.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Identity.Api.Modules.Users.Controllers;

[ApiController, Route("api/users")]
public sealed class UsersController(IUserService service, IAuthService auth) : ControllerBase
{
    /// <summary>Admin-created account. Roles that are inactive or unknown are skipped and reported in the message.</summary>
    [HttpPost, Authorize(Policy = "USERS_CREATE")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Create(UserCreateDto request, CancellationToken ct)
    {
        var registered = await auth.RegisterAsync(
            new RegisterRequestDto
            {
                Email = request.Email,
                Password = request.Password,
                Language = request.Language,
            },
            ct,
            createdByAdmin: true
        );
        if (registered is null)
            return Conflict(ApiResponse<UserDto>.Fail("An account with this email already exists."));
        var skipped = 0;
        foreach (var roleId in request.RoleIds.Distinct())
            if (!await service.AssignRoleAsync(registered.Id, roleId, ActorId(), ct))
                skipped++;
        var user = await service.GetByIdAsync(registered.Id, ct);
        var message = skipped == 0 ? "User created." : $"User created. {skipped} role(s) could not be assigned.";
        return CreatedAtAction(nameof(Get), new { id = registered.Id }, ApiResponse<UserDto>.Ok(user!, message));
    }

    [HttpGet, Authorize(Policy = "USERS_VIEW")]
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> List(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        CancellationToken ct = default
    ) => Ok(ApiResponse<PagedResult<UserDto>>.Ok(await service.SearchAsync(search, page, pageSize, ct)));

    [HttpGet("{id:guid}"), Authorize(Policy = "USERS_VIEW")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Get(Guid id, CancellationToken ct)
    {
        var x = await service.GetByIdAsync(id, ct);
        return x is null ? NotFound(ApiResponse<UserDto>.Fail("User not found.")) : Ok(ApiResponse<UserDto>.Ok(x));
    }

    [HttpPut("{id:guid}"), Authorize(Policy = "USERS_UPDATE")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Update(Guid id, UserUpdateDto request, CancellationToken ct)
    {
        var x = await service.UpdateAsync(id, request, ActorId(), ct);
        return x is null ? NotFound(ApiResponse<UserDto>.Fail("User not found.")) : Ok(ApiResponse<UserDto>.Ok(x, "User updated."));
    }

    [HttpPost("{id:guid}/roles"), Authorize(Policy = "USERS_CREATE")]
    public async Task<ActionResult<ApiResponse<object>>> AssignRole(Guid id, UserRoleAssignmentDto request, CancellationToken ct) =>
        await service.AssignRoleAsync(id, request.RoleId!.Value, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { userId = id, roleId = request.RoleId }, "Role assigned."))
            : NotFound(ApiResponse<object>.Fail("User or active role not found."));

    [HttpDelete("{id:guid}/roles/{roleId:guid}"), Authorize(Policy = "USERS_UPDATE")]
    public async Task<ActionResult<ApiResponse<object>>> RemoveRole(Guid id, Guid roleId, CancellationToken ct) =>
        await service.RemoveRoleAsync(id, roleId, ActorId(), ct)
            ? Ok(ApiResponse<object>.Ok(new { userId = id, roleId }, "Role removed."))
            : NotFound(ApiResponse<object>.Fail("Active user role assignment not found."));

    private Guid? ActorId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
