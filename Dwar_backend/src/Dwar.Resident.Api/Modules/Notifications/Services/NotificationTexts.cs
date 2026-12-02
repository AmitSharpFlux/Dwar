using System.Reflection;
using System.Text.Json;

namespace Dwar.Resident.Api.Modules.Notifications.Services;

/// <summary>
/// Translates notification texts into English, Marathi or Hindi. Like the apps, the English text is the key and
/// {{name}} placeholders are filled from the notification's arguments; an argument whose value is itself a key
/// (e.g. "Guest") is translated too. Texts live in Localization/notification-texts.json (embedded).
/// </summary>
public sealed class NotificationTexts
{
    public static readonly IReadOnlySet<string> Languages = new HashSet<string> { "en", "mr", "hi" };
    private static readonly Lazy<NotificationTexts> SharedInstance = new(() => new NotificationTexts());

    /// <summary>The embedded texts, loaded once.</summary>
    public static NotificationTexts Shared => SharedInstance.Value;
    private readonly Dictionary<string, Dictionary<string, string>> texts;

    public NotificationTexts()
        : this(LoadEmbedded()) { }

    public NotificationTexts(Dictionary<string, Dictionary<string, string>> texts) => this.texts = texts;

    public static string NormalizeLanguage(string? code)
    {
        var c = code?.Trim().ToLowerInvariant() ?? "en";
        if (c.Length > 2)
            c = c[..2];
        return Languages.Contains(c) ? c : "en";
    }

    public string Translate(string key, string language) =>
        language != "en"
        && texts.TryGetValue(key, out var byLang)
        && byLang.TryGetValue(language, out var value)
        && !string.IsNullOrWhiteSpace(value)
            ? value
            : key;

    public string Render(string key, IReadOnlyDictionary<string, string>? args, string language)
    {
        var lang = NormalizeLanguage(language);
        var text = Translate(key, lang);
        if (args is null)
            return text;
        foreach (var (name, value) in args)
            text = text.Replace("{{" + name + "}}", Translate(value, lang));
        return text;
    }

    private static Dictionary<string, Dictionary<string, string>> LoadEmbedded()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames().Single(x => x.EndsWith("notification-texts.json", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var json = JsonDocument.Parse(stream);
        var result = new Dictionary<string, Dictionary<string, string>>();
        foreach (var entry in json.RootElement.EnumerateObject())
        {
            if (entry.Name.StartsWith('_') || entry.Value.ValueKind != JsonValueKind.Object)
                continue;
            result[entry.Name] = entry.Value.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString() ?? string.Empty);
        }
        return result;
    }
}
