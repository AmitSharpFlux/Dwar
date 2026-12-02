using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Notifications.Entities;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Tests.Resident;

/// <summary>Records what would go to Firebase and answers with queued outcomes.</summary>
internal sealed class FakePushSender : IPushSender
{
    public List<PushMessage> Sent { get; } = [];
    public Queue<PushOutcome> Outcomes { get; } = new();
    public bool IsEnabled => true;

    public Task<IReadOnlyList<PushOutcome>> SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken ct)
    {
        Sent.AddRange(messages);
        return Task.FromResult<IReadOnlyList<PushOutcome>>(
            messages.Select(_ => Outcomes.Count > 0 ? Outcomes.Dequeue() : PushOutcome.Sent).ToArray()
        );
    }
}

public sealed class PushNotificationTests : IDisposable
{
    private readonly ResidentDbContext db = new(
        new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
    );
    private readonly ManualClock clock = new(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly FakePushSender sender = new();
    private readonly PushDispatcher dispatcher;
    private readonly Guid priya = Guid.NewGuid();
    private readonly Guid guard = Guid.NewGuid();

    public PushNotificationTests() => dispatcher = new PushDispatcher(db, sender, NotificationTexts.Shared, clock);

    public void Dispose() => db.Dispose();

    private DeviceToken Device(Guid user, string token, string language)
    {
        var d = new DeviceToken
        {
            UserId = user,
            Token = token,
            Language = language,
            LastSeenAt = clock.Now,
        };
        db.DeviceTokens.Add(d);
        return d;
    }

    private InternalNotification Approval(Guid recipient, Guid? actor = null)
    {
        var n = Notifications.Build(
            Guid.NewGuid(),
            Guid.NewGuid(),
            recipient,
            "GATE_APPROVAL_REQUEST",
            "{{type}} at the gate",
            "{{who}} is at the gate for {{flat}}. Approve or deny entry.",
            new Dictionary<string, string>
            {
                ["type"] = "Delivery",
                ["who"] = "Rahul (Swift Parcels)",
                ["flat"] = "Tower A · A-101",
            },
            "GateVisit",
            Guid.NewGuid(),
            actor ?? guard
        );
        n.CreatedAt = clock.Now;
        db.InternalNotifications.Add(n);
        return n;
    }

    [Fact]
    public void Texts_AreRenderedInEnglishMarathiAndHindi_IncludingTranslatedArguments()
    {
        var texts = NotificationTexts.Shared;
        var args = new Dictionary<string, string> { ["type"] = "Guest" };
        Assert.Equal("Guest at the gate", texts.Render("{{type}} at the gate", args, "en"));
        Assert.Equal("गेटवर पाहुणे", texts.Render("{{type}} at the gate", args, "mr"));
        Assert.Equal("गेट पर मेहमान", texts.Render("{{type}} at the gate", args, "hi"));
        Assert.Equal("Something new", texts.Render("Something new", null, "hi"));
        Assert.Equal("en", NotificationTexts.NormalizeLanguage("fr"));
        Assert.Equal("mr", NotificationTexts.NormalizeLanguage("mr-IN"));
    }

    [Fact]
    public void BuiltNotification_KeepsEnglishTextAndTheTemplates()
    {
        var n = Approval(priya);
        Assert.Equal("Delivery at the gate", n.Title);
        Assert.Equal("Rahul (Swift Parcels) is at the gate for Tower A · A-101. Approve or deny entry.", n.Message);
        Assert.Equal("{{type}} at the gate", n.TitleKey);
        Assert.Contains("Swift Parcels", n.MessageArgs);
    }

    [Fact]
    public async Task EachPhoneGetsThePushInItsOwnLanguage()
    {
        Device(priya, "token-marathi-phone-000000", "mr");
        Device(priya, "token-hindi-tablet-0000000", "hi");
        var n = Approval(priya);
        await db.SaveChangesAsync();

        Assert.Equal(1, await dispatcher.DispatchAsync(CancellationToken.None));
        Assert.Equal(2, sender.Sent.Count);
        var mr = sender.Sent.Single(x => x.Token.Contains("marathi"));
        var hi = sender.Sent.Single(x => x.Token.Contains("hindi"));
        Assert.Equal("गेटवर डिलिव्हरी", mr.Title);
        Assert.Equal("Rahul (Swift Parcels) Tower A · A-101 साठी गेटवर आहेत. प्रवेश मंजूर करा किंवा नाकारा.", mr.Body);
        Assert.Equal("गेट पर डिलीवरी", hi.Title);
        Assert.Equal(PushDispatcher.UrgentChannel, mr.ChannelId);
        Assert.Equal(n.Id.ToString(), mr.Data["notificationId"]);
        Assert.NotNull((await db.InternalNotifications.SingleAsync()).PushedAt);

        // Already pushed: nothing more is sent.
        Assert.Equal(0, await dispatcher.DispatchAsync(CancellationToken.None));
        Assert.Equal(2, sender.Sent.Count);
    }

    [Fact]
    public async Task UninstalledAppTokens_AreDeactivated()
    {
        var gone = Device(priya, "token-uninstalled-app-0000", "en");
        Approval(priya);
        await db.SaveChangesAsync();
        sender.Outcomes.Enqueue(PushOutcome.InvalidToken);

        await dispatcher.DispatchAsync(CancellationToken.None);
        Assert.False(gone.IsActive);
        Assert.NotNull((await db.InternalNotifications.SingleAsync()).PushedAt);
    }

    [Fact]
    public async Task FailedSends_AreRetriedThenGivenUp()
    {
        Device(priya, "token-flaky-network-000000", "en");
        var n = Approval(priya);
        await db.SaveChangesAsync();
        for (var i = 0; i < PushDispatcher.MaxAttempts; i++)
            sender.Outcomes.Enqueue(PushOutcome.Failed);

        await dispatcher.DispatchAsync(CancellationToken.None);
        Assert.Null(n.PushedAt);
        Assert.Equal(1, n.PushAttempts);
        await dispatcher.DispatchAsync(CancellationToken.None);
        await dispatcher.DispatchAsync(CancellationToken.None);
        Assert.Equal(PushDispatcher.MaxAttempts, n.PushAttempts);
        Assert.NotNull(n.PushedAt);
        Assert.Equal(PushDispatcher.MaxAttempts, sender.Sent.Count);
    }

    [Fact]
    public async Task OwnActions_OldNotifications_AndUsersWithoutPhones_AreNotPushed()
    {
        Device(priya, "token-priya-phone-00000000", "en");
        Approval(priya, actor: priya); // e.g. submitting her own registration
        var old = Approval(priya);
        old.CreatedAt = clock.Now - PushDispatcher.MaxAge - TimeSpan.FromMinutes(1);
        Approval(Guid.NewGuid()); // recipient has no registered phone
        await db.SaveChangesAsync();

        Assert.Equal(3, await dispatcher.DispatchAsync(CancellationToken.None));
        Assert.Empty(sender.Sent);
        Assert.All(await db.InternalNotifications.ToListAsync(), x => Assert.NotNull(x.PushedAt));
    }

    [Fact]
    public async Task SignedOutPhones_DoNotReceivePushes()
    {
        var phone = Device(priya, "token-signed-out-phone-000", "hi");
        phone.IsActive = false;
        Approval(priya);
        await db.SaveChangesAsync();

        await dispatcher.DispatchAsync(CancellationToken.None);
        Assert.Empty(sender.Sent);
    }
}
