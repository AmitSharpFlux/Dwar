using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Microsoft.IdentityModel.Tokens;

namespace Dwar.Identity.Api.Modules.Auth.Services;

public sealed class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    public (string Token, DateTimeOffset ExpiresAt) CreateToken(User user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        };
        claims.AddRange(user.UserRoles.Where(x => x.IsActive && x.Role.IsActive).Select(x => new Claim(ClaimTypes.Role, x.Role.Name)));
        claims.AddRange(
            user.UserRoles.Where(x => x.IsActive && x.Role.IsActive)
                .SelectMany(x => x.Role.RolePermissions)
                .Where(x => x.IsActive && x.Permission.IsActive)
                .Select(x => x.Permission.Code)
                .Distinct()
                .Select(x => new Claim("permission", x))
        );
        var expires = DateTimeOffset.UtcNow.AddHours(1);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!));
        var token = new JwtSecurityToken(
            configuration["Jwt:Issuer"],
            configuration["Jwt:Audience"],
            claims,
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
