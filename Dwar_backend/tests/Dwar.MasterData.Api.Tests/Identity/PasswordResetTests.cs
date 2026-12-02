using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Dtos;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Dwar.Identity.Api.Modules.Auth.Repositories;
using Dwar.Identity.Api.Modules.Auth.Services;
using Dwar.Identity.Api.Modules.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests.Identity;

/// <summary>Welcome emails, forgot password and reset links.</summary>
public sealed class PasswordResetTests : IDisposable
{
    private sealed class Clock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly IdentityDbContext db = new(
        new DbContextOptionsBuilder<IdentityDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
    );
    private readonly Clock clock = new(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly PasswordHasher<User> hasher = new();
    private readonly AccountEmails emails;
    private readonly PasswordResetService resets;
    private readonly CancellationToken ct = CancellationToken.None;

    public PasswordResetTests()
    {
        emails = new AccountEmails(db, new EmailOptions { AppUrl = "https://app.example.com/" });
        resets = new PasswordResetService(db, hasher, emails, clock);
    }

    public void Dispose() => db.Dispose();

    private User AddUser(string email = "priya@example.com", bool active = true)
    {
        var user = new User { Email = email, IsActive = active };
        user.PasswordHash = hasher.HashPassword(user, "OldPassword1");
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    /// <summary>The token is only in the emailed link: read it from there.</summary>
    private static string TokenFrom(EmailMessage email)
    {
        var marker = "reset-password?token=";
        var start = email.TextBody.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = email.TextBody.IndexOfAny(['\r', '\n'], start);
        return Uri.UnescapeDataString(email.TextBody[start..end]);
    }

    [Fact]
    public async Task ForgotPassword_EmailsALink_InTheRequestedLanguage_AndStoresOnlyAHash()
    {
        AddUser();
        await resets.RequestAsync(" PRIYA@example.com ", "hi", ct);

        var email = await db.EmailMessages.SingleAsync();
        Assert.Equal("account.password_reset", email.Template);
        Assert.Equal("Dwar · अपना Dwar पासवर्ड रीसेट करें", email.Subject);
        Assert.Contains("https://app.example.com/reset-password?token=", email.HtmlBody);
        var token = TokenFrom(email);
        var row = await db.PasswordResetTokens.SingleAsync();
        Assert.NotEqual(token, row.TokenHash);
        Assert.Equal(PasswordResetService.Hash(token), row.TokenHash);
        Assert.Equal(clock.Now + PasswordResetService.ResetLifetime, row.ExpiresAt);
    }

    [Fact]
    public async Task ForgotPassword_SendsNothing_ForUnknownOrInactiveAccounts_OrTooManyRequests()
    {
        AddUser("inactive@example.com", active: false);
        AddUser();
        await resets.RequestAsync("nobody@example.com", "en", ct);
        await resets.RequestAsync("inactive@example.com", "en", ct);
        Assert.Empty(db.EmailMessages);

        for (var i = 0; i < 5; i++)
            await resets.RequestAsync("priya@example.com", "en", ct);
        Assert.Equal(PasswordResetService.HourlyLimit, await db.EmailMessages.CountAsync());
    }

    [Fact]
    public async Task Reset_ChangesThePassword_Once_AndConfirmsByEmail()
    {
        var user = AddUser();
        await resets.RequestAsync(user.Email, "en", ct);
        await resets.RequestAsync(user.Email, "en", ct);
        var tokens = (await db.EmailMessages.OrderBy(x => x.CreatedAt).ToListAsync()).Select(TokenFrom).ToArray();

        Assert.True(await resets.ResetAsync(tokens[0], "NewPassword2", "mr", ct));
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, user.PasswordHash, "NewPassword2"));
        Assert.Contains(await db.EmailMessages.ToListAsync(), x => x.Template == "account.password_changed" && x.Subject.Contains("पासवर्ड बदलला"));

        // Used links and the user's other open links stop working.
        Assert.False(await resets.ResetAsync(tokens[0], "Another3pass", "en", ct));
        Assert.False(await resets.ResetAsync(tokens[1], "Another3pass", "en", ct));
        Assert.False(await resets.ResetAsync("not-a-real-token-at-all-000000", "Another3pass", "en", ct));
    }

    [Fact]
    public async Task Reset_FailsAfterTheLinkExpires()
    {
        AddUser();
        await resets.RequestAsync("priya@example.com", "en", ct);
        var token = TokenFrom(await db.EmailMessages.SingleAsync());
        clock.Now += PasswordResetService.ResetLifetime + TimeSpan.FromMinutes(1);
        Assert.False(await resets.ResetAsync(token, "NewPassword2", "en", ct));
    }

    [Fact]
    public async Task Register_SendsAWelcomeEmail_AndAdminCreatedAccountsGetASetPasswordLink()
    {
        var service = new AuthService(
            new AuthRepository(db),
            new UnitOfWork(db),
            hasher,
            Substitute.For<IJwtTokenService>(),
            emails,
            resets
        );

        await service.RegisterAsync(new RegisterRequestDto { Email = "New@Example.com", Password = "Password1!", Language = "mr" }, ct);
        var welcome = await db.EmailMessages.SingleAsync();
        Assert.Equal("new@example.com", welcome.ToAddress);
        Assert.Equal("Dwar · Dwar मध्ये आपले स्वागत आहे", welcome.Subject);
        Assert.Contains("https://app.example.com/login", welcome.HtmlBody);

        var created = await service.RegisterAsync(new RegisterRequestDto { Email = "staff@example.com", Password = "Password1!" }, ct, createdByAdmin: true);
        var invite = await db.EmailMessages.SingleAsync(x => x.ToAddress == "staff@example.com");
        Assert.Equal("account.created", invite.Template);
        var token = TokenFrom(invite);
        Assert.Equal(clock.Now + PasswordResetService.InviteLifetime, (await db.PasswordResetTokens.SingleAsync(x => x.UserId == created!.Id)).ExpiresAt);
        Assert.True(await resets.ResetAsync(token, "MyOwnPassword9", "en", ct));
    }
}
