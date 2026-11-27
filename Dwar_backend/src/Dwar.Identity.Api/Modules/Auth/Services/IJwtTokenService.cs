using Dwar.Identity.Api.Modules.Auth.Entities;

namespace Dwar.Identity.Api.Modules.Auth.Services;

public interface IJwtTokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(User user);
}
