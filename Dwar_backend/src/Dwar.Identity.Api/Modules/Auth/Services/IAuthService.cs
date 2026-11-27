using Dwar.Identity.Api.Modules.Auth.Dtos;

namespace Dwar.Identity.Api.Modules.Auth.Services;

public interface IAuthService
{
    Task<RegisteredUserDto?> RegisterAsync(RegisterRequestDto request, CancellationToken ct);
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct);
    Task<CurrentUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct);
}
