using System.Security.Cryptography;
using System.Text;
using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Modules.Auth.Services;

/// <summary>Forgot-password and set-password links: random one-time tokens, stored only as hashes.</summary>
public sealed class PasswordResetService(IdentityDbContext db, IPasswordHasher<User> hasher, AccountEmails emails, TimeProvider clock)
{
    public static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(1);
    public static readonly TimeSpan InviteLifetime = TimeSpan.FromHours(72);

    /// <summary>Reset emails per account per hour: stops anyone flooding a mailbox.</summary>
    public const int HourlyLimit = 3;

    /// <summary>
    /// Emails a reset link when the address belongs to an active account. Says nothing either way, so the form cannot
    /// be used to find out who has an account.
    /// </summary>
    public async Task RequestAsync(string email, string? language, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == normalized && x.IsActive, ct);
        if (user is null)
            return;
        var since = clock.GetUtcNow().AddHours(-1);
        if (await db.PasswordResetTokens.CountAsync(x => x.UserId == user.Id && x.CreatedAt > since, ct) >= HourlyLimit)
            return;
        emails.PasswordReset(user.Email, language, NewToken(user.Id, ResetLifetime));
        await db.SaveChangesAsync(ct);
    }

    /// <summary>A set-password link for a new account (sent in the account-created email). Saved with the caller's SaveChanges.</summary>
    public string NewInviteToken(Guid userId) => NewToken(userId, InviteLifetime);

    /// <summary>Sets the new password when the token is valid, unused and not expired. Every other open link of the user stops working.</summary>
    public async Task<bool> ResetAsync(string token, string newPassword, string? language, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var hash = Hash(token.Trim());
        var row = await db.PasswordResetTokens.SingleOrDefaultAsync(x => x.TokenHash == hash && x.IsActive, ct);
        if (row is null || row.UsedAt is not null || row.ExpiresAt < now)
            return false;
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == row.UserId && x.IsActive, ct);
        if (user is null)
            return false;
        user.PasswordHash = hasher.HashPassword(user, newPassword);
        user.UpdatedAt = now;
        user.UpdatedBy = user.Id;
        foreach (var open in await db.PasswordResetTokens.Where(x => x.UserId == user.Id && x.UsedAt == null).ToListAsync(ct))
        {
            open.UsedAt = now;
            open.UpdatedAt = now;
        }
        emails.PasswordChanged(user.Email, language);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private string NewToken(Guid userId, TimeSpan lifetime)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        db.PasswordResetTokens.Add(
            new PasswordResetToken
            {
                UserId = userId,
                TokenHash = Hash(token),
                ExpiresAt = clock.GetUtcNow() + lifetime,
                CreatedAt = clock.GetUtcNow(),
            }
        );
        return token;
    }

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
