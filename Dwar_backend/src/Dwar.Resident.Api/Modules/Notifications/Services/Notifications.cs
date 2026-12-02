using System.Text.Json;
using Dwar.Resident.Api.Modules.Notifications.Entities;

namespace Dwar.Resident.Api.Modules.Notifications.Services;

/// <summary>
/// Builds an in-app notification that can be shown and pushed in any app language: it keeps the English
/// templates and arguments, and stores the English rendering in Title/Message for older clients and the web.
/// The push worker sends it to the recipient's phones a few seconds later.
/// </summary>
public static class Notifications
{
    /// <summary>Events that need attention right away use the high-priority Android channel.</summary>
    public static readonly IReadOnlySet<string> Urgent = new HashSet<string>
    {
        "GATE_APPROVAL_REQUEST",
        "GATE_PARCEL_AT_GATE",
        "GATE_ALERT_ACKNOWLEDGED",
        "GATE_ALERT_RESOLVED",
    };

    public static InternalNotification Build(
        Guid organizationId,
        Guid communityId,
        Guid recipientUserId,
        string eventCode,
        string titleKey,
        string messageKey,
        IReadOnlyDictionary<string, string>? args,
        string relatedEntityType,
        Guid relatedEntityId,
        Guid? actor = null
    )
    {
        var texts = NotificationTexts.Shared;
        return new InternalNotification
        {
            OrganizationId = organizationId,
            CommunityId = communityId,
            RecipientUserId = recipientUserId,
            EventCode = eventCode,
            Title = Truncate(texts.Render(titleKey, args, "en"), 200),
            Message = Truncate(texts.Render(messageKey, args, "en"), 2000),
            TitleKey = Truncate(titleKey, 200),
            MessageKey = Truncate(messageKey, 500),
            MessageArgs = args is null || args.Count == 0 ? null : JsonSerializer.Serialize(args),
            RelatedEntityType = relatedEntityType,
            RelatedEntityId = relatedEntityId,
            CreatedBy = actor,
        };
    }

    public static IReadOnlyDictionary<string, string> ParseArgs(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, string>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
