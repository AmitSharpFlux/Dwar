using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Auth.Dtos;
using Dwar.Identity.Api.Modules.Auth.Services;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Identity.Api.Modules.Auth.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(IAuthService service, PasswordResetService resets) : ControllerBase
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

    /// <summary>Emails a reset link if the address has an account. The answer is the same either way.</summary>
    [HttpPost("forgot-password")]
    public async Task<ActionResult<ApiResponse<object>>> ForgotPassword(ForgotPasswordRequestDto request, CancellationToken ct)
    {
        await resets.RequestAsync(request.Email, request.Language, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "If an account exists for this email, a reset link has been sent."));
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult<ApiResponse<object>>> ResetPassword(ResetPasswordRequestDto request, CancellationToken ct) =>
        await resets.ResetAsync(request.Token, request.NewPassword, request.Language, ct)
            ? Ok(ApiResponse<object>.Ok(new { }, "Your password was changed. Sign in with the new password."))
            : BadRequest(ApiResponse<object>.Fail("This link is invalid or has expired. Ask for a new one."));
}
