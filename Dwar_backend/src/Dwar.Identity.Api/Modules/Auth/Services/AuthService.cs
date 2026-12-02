using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Dtos;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Dwar.Identity.Api.Modules.Auth.Repositories;
using Microsoft.AspNetCore.Identity;

namespace Dwar.Identity.Api.Modules.Auth.Services;

public sealed class AuthService(
    IAuthRepository repository,
    IUnitOfWork unitOfWork,
    IPasswordHasher<User> passwordHasher,
    IJwtTokenService jwt,
    AccountEmails? emails = null,
    PasswordResetService? resets = null
) : IAuthService
{
    public async Task<RegisteredUserDto?> RegisterAsync(RegisterRequestDto request, CancellationToken ct, bool createdByAdmin = false)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await repository.EmailExistsAsync(email, ct))
            return null;
        var user = new User { Email = email };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        repository.Add(user);
        await unitOfWork.SaveChangesAsync(ct);
        // Sent after the account exists, so a mail problem never blocks sign-up; the email worker retries failures.
        if (emails is not null)
        {
            if (createdByAdmin && resets is not null)
                emails.AccountCreated(user.Email, request.Language, resets.NewInviteToken(user.Id));
            else
                emails.Welcome(user.Email, request.Language);
            await unitOfWork.SaveChangesAsync(ct);
        }
        return new(user.Id, user.Email);
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct)
    {
        var user = await repository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);
        if (
            user is null
            || !user.IsActive
            || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed
        )
            return null;
        var result = jwt.CreateToken(user);
        return new(result.Token, result.ExpiresAt);
    }

    public async Task<CurrentUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await repository.GetByIdAsync(userId, ct);
        if (user is null || !user.IsActive)
            return null;
        var roles = user.UserRoles.Select(x => x.Role.Name).Distinct().ToArray();
        var permissions = user.UserRoles.SelectMany(x => x.Role.RolePermissions).Select(x => x.Permission.Code).Distinct().ToArray();
        return new(user.Id, user.Email, roles, permissions);
    }
}
