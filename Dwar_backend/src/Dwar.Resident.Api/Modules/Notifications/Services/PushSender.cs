using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;

namespace Dwar.Resident.Api.Modules.Notifications.Services;

/// <summary>
/// Firebase settings ("Firebase" section). Put the service-account key in user-secrets / environment, never in git:
///   Firebase:CredentialsPath = full path to the service-account JSON file downloaded from the Firebase console, or
///   Firebase:CredentialsJson = the JSON content itself (handy for environment variables on a server).
/// Push is off until one of them is set; notifications still appear in the app.
/// </summary>
public sealed class FirebaseOptions
{
    public string? CredentialsPath { get; set; }
    public string? CredentialsJson { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(CredentialsPath) || !string.IsNullOrWhiteSpace(CredentialsJson);
}

public sealed record PushMessage(string Token, string Title, string Body, string ChannelId, IReadOnlyDictionary<string, string> Data);

public enum PushOutcome
{
    Sent,

    /// <summary>The token no longer exists (app uninstalled, data cleared): stop sending to it.</summary>
    InvalidToken,
    Failed,
}

public interface IPushSender
{
    bool IsEnabled { get; }
    Task<IReadOnlyList<PushOutcome>> SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken ct);
}

/// <summary>Used when Firebase is not configured: nothing is sent.</summary>
public sealed class DisabledPushSender : IPushSender
{
    public bool IsEnabled => false;

    public Task<IReadOnlyList<PushOutcome>> SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<PushOutcome>>(messages.Select(_ => PushOutcome.Failed).ToArray());
}

/// <summary>Sends through Firebase Cloud Messaging (HTTP v1 via the Firebase Admin SDK).</summary>
public sealed class FirebasePushSender : IPushSender
{
    private readonly FirebaseMessaging messaging;

    public FirebasePushSender(FirebaseOptions options)
    {
        var credential = !string.IsNullOrWhiteSpace(options.CredentialsJson)
            ? GoogleCredential.FromJson(options.CredentialsJson)
            : GoogleCredential.FromFile(options.CredentialsPath);
        var app = FirebaseApp.GetInstance("dwar") ?? FirebaseApp.Create(new AppOptions { Credential = credential }, "dwar");
        messaging = FirebaseMessaging.GetMessaging(app);
    }

    public bool IsEnabled => true;

    public async Task<IReadOnlyList<PushOutcome>> SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken ct)
    {
        var outcomes = new List<PushOutcome>(messages.Count);
        // FCM accepts at most 500 messages per batch.
        foreach (var chunk in messages.Chunk(500))
        {
            var batch = await messaging.SendEachAsync(chunk.Select(ToFcm).ToList(), ct);
            outcomes.AddRange(
                batch.Responses.Select(r =>
                    r.IsSuccess ? PushOutcome.Sent
                    : r.Exception?.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.SenderIdMismatch
                        ? PushOutcome.InvalidToken
                    : PushOutcome.Failed
                )
            );
        }
        return outcomes;
    }

    private static Message ToFcm(PushMessage m) =>
        new()
        {
            Token = m.Token,
            Notification = new Notification { Title = m.Title, Body = m.Body },
            Data = m.Data,
            Android = new AndroidConfig
            {
                Priority = Priority.High,
                Notification = new AndroidNotification { ChannelId = m.ChannelId },
            },
        };
}
