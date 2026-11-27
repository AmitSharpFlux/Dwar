using System.Security.Claims;
using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Auth.Dtos;
using Dwar.Identity.Api.Modules.Auth.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Identity.Api.Modules.Auth.Controllers;

[ApiController, Route("api/users"), Authorize]
public sealed class UsersController(IAuthService service) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<CurrentUserDto>>> Me(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return Unauthorized(ApiResponse<CurrentUserDto>.Fail("The token does not identify a valid user."));
        var result = await service.GetCurrentUserAsync(id, ct);
        return result is null
            ? Unauthorized(ApiResponse<CurrentUserDto>.Fail("The user is inactive or no longer exists."))
            : Ok(ApiResponse<CurrentUserDto>.Ok(result));
    }
}
