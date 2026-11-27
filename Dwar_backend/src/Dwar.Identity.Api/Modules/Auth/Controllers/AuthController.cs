using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Auth.Dtos;
using Dwar.Identity.Api.Modules.Auth.Services;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Identity.Api.Modules.Auth.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<RegisteredUserDto>>> Register(RegisterRequestDto request, CancellationToken ct)
    {
        var result = await service.RegisterAsync(request, ct);
        return result is null
            ? Conflict(ApiResponse<RegisteredUserDto>.Fail("An account with this email already exists."))
            : StatusCode(201, ApiResponse<RegisteredUserDto>.Ok(result, "Registration successful."));
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login(LoginRequestDto request, CancellationToken ct)
    {
        var result = await service.LoginAsync(request, ct);
        return result is null
            ? Unauthorized(ApiResponse<LoginResponseDto>.Fail("Invalid email or password."))
            : Ok(ApiResponse<LoginResponseDto>.Ok(result, "Login successful."));
    }
}
