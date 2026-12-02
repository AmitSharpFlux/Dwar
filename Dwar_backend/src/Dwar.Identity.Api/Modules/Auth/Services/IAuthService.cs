using Dwar.Identity.Api.Modules.Auth.Dtos;

namespace Dwar.Identity.Api.Modules.Auth.Services;

public interface IAuthService
{
    /// <summary>Creates the account and queues a welcome email (or, when an admin created it, an email with a set-password link).</summary>
    Task<RegisteredUserDto?> RegisterAsync(RegisterRequestDto request, CancellationToken ct, bool createdByAdmin = false);
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct);
    Task<CurrentUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct);
}
