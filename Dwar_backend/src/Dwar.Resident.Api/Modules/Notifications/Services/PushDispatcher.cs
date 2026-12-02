using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Notifications.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Notifications.Services;

/// <summary>
/// Sends new in-app notifications to the recipient's phones, each in the language chosen in that phone's app.
/// A notification is pushed once; failed sends are retried up to <see cref="MaxAttempts"/> times, and anything
/// older than <see cref="MaxAge"/> is no longer pushed (it is still in the app's notification list).
/// </summary>
public sealed class PushDispatcher(ResidentDbContext db, IPushSender sender, NotificationTexts texts, TimeProvider clock)
{
    public const int MaxAttempts = 3;
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(1);
    public const string UrgentChannel = "gate_urgent";
    public const string GeneralChannel = "general";

    /// <summary>Processes one batch; returns how many notifications were finished.</summary>
    public async Task<int> DispatchAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var oldest = now - MaxAge;
        var pending = await db
            .InternalNotifications.Where(x => x.PushedAt == null && x.IsActive)
            .OrderBy(x => x.CreatedAt)
            .Take(100)
            .ToListAsync(ct);
        if (pending.Count == 0)
            return 0;

        var users = pending.Where(x => x.RecipientUserId != null).Select(x => x.RecipientUserId!.Value).Distinct().ToArray();
        var devices = await db.DeviceTokens.Where(x => users.Contains(x.UserId) && x.IsActive).ToListAsync(ct);
        var messages = new List<(InternalNotification Notification, DeviceToken Device, PushMessage Message)>();
        foreach (var n in pending)
        {
            // Nothing to push: too old, no recipient, or the user did it themselves (e.g. submitted their own registration).
            if (n.CreatedAt < oldest || n.RecipientUserId is null || n.CreatedBy == n.RecipientUserId || n.PushAttempts >= MaxAttempts)
                continue;
            var args = Notifications.ParseArgs(n.MessageArgs);
            foreach (var device in devices.Where(d => d.UserId == n.RecipientUserId))
                messages.Add(
                    (
                        n,
                        device,
                        new PushMessage(
                            device.Token,
                            texts.Render(n.TitleKey ?? n.Title, args, device.Language),
                            texts.Render(n.MessageKey ?? n.Message, args, device.Language),
                            Notifications.Urgent.Contains(n.EventCode) ? UrgentChannel : GeneralChannel,
                            new Dictionary<string, string>
                            {
                                ["notificationId"] = n.Id.ToString(),
                                ["eventCode"] = n.EventCode,
                                ["entityType"] = n.RelatedEntityType,
                                ["entityId"] = n.RelatedEntityId.ToString(),
                            }
                        )
                    )
                );
        }

        var outcomes = messages.Count == 0 ? [] : await sender.SendAsync(messages.Select(x => x.Message).ToArray(), ct);
        var failed = new HashSet<Guid>();
        for (var i = 0; i < messages.Count; i++)
        {
            var outcome = i < outcomes.Count ? outcomes[i] : PushOutcome.Failed;
            if (outcome == PushOutcome.InvalidToken)
            {
                messages[i].Device.IsActive = false;
                messages[i].Device.UpdatedAt = now;
            }
            else if (outcome == PushOutcome.Failed)
                failed.Add(messages[i].Notification.Id);
        }
        var finished = 0;
        foreach (var n in pending)
        {
            if (failed.Contains(n.Id))
            {
                n.PushAttempts++;
                if (n.PushAttempts < MaxAttempts)
                    continue;
            }
            n.PushedAt = now;
            finished++;
        }
        await db.SaveChangesAsync(ct);
        return finished;
    }
}

/// <summary>Runs the dispatcher every few seconds when Firebase is configured.</summary>
public sealed class PushWorker(IServiceScopeFactory scopes, IPushSender sender, ILogger<PushWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!sender.IsEnabled)
        {
            logger.LogWarning("Push notifications are off: set Firebase:CredentialsPath (or Firebase:CredentialsJson) to enable them.");
            return;
        }
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<PushDispatcher>();
                // A full batch means there may be more waiting; failed sends wait for the next tick.
                while (await dispatcher.DispatchAsync(stoppingToken) >= 100) { }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "Push dispatch cycle failed");
            }
        }
    }
}
