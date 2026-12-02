using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Dwar.Resident.Api.Modules.Files.Services;

/// <summary>
/// Signed, time-limited links to files ("…/files/{id}/content?exp=…&amp;sig=…"). Whoever may see a visit, daily help,
/// resident or profile gets the link inside that record, so images work in &lt;img&gt; tags and on the phone without the
/// sign-in token. Links are valid for 12–24 hours and stay the same for 12 hours, so the apps can cache images.
/// </summary>
public sealed class FileLinks
{
    private static readonly TimeSpan Bucket = TimeSpan.FromHours(12);
    private readonly byte[] key;
    private readonly string prefix;
    private readonly TimeProvider clock;

    public FileLinks(StorageOptions options, string? jwtSigningKey, TimeProvider clock)
    {
        this.clock = clock;
        prefix = options.PublicPathPrefix.EndsWith('/') ? options.PublicPathPrefix : options.PublicPathPrefix + "/";
        key = !string.IsNullOrWhiteSpace(options.UrlSigningKey)
            ? Encoding.UTF8.GetBytes(options.UrlSigningKey)
            : HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(jwtSigningKey ?? throw new InvalidOperationException("Storage:UrlSigningKey or Jwt:SigningKey is required.")),
                "dwar-file-links"u8.ToArray()
            );
    }

    /// <summary>For tests.</summary>
    public static FileLinks ForTests(TimeProvider clock) => new(new StorageOptions(), "test-signing-key-for-file-links-only", clock);

    public string? Url(Guid? fileId)
    {
        if (fileId is not { } id)
            return null;
        var ticks = clock.GetUtcNow().Add(Bucket).Ticks;
        var expires = new DateTimeOffset(ticks - ticks % Bucket.Ticks, TimeSpan.Zero).Add(Bucket).ToUnixTimeSeconds();
        return $"{prefix}files/{id}/content?exp={expires}&sig={Sign(id, expires)}";
    }

    public bool IsValid(Guid fileId, long expires, string? signature)
    {
        if (string.IsNullOrEmpty(signature) || clock.GetUtcNow().ToUnixTimeSeconds() > expires)
            return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sign(fileId, expires)), Encoding.ASCII.GetBytes(signature));
    }

    /// <summary>Seconds until the link expires (for the cache header).</summary>
    public long SecondsLeft(long expires) => Math.Max(0, expires - clock.GetUtcNow().ToUnixTimeSeconds());

    private string Sign(Guid id, long expires) =>
        Base64UrlEncode(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{id:N}.{expires.ToString(CultureInfo.InvariantCulture)}")));

    private static string Base64UrlEncode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
