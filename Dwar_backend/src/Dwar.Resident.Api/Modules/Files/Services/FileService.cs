using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Files.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Files.Services;

public sealed record UploadedFileDto(Guid Id, string Purpose, string FileName, string ContentType, long SizeBytes, string Url);

public sealed record ResidentDocumentDto(
    Guid Id,
    string DocumentType,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt,
    string Url
);

/// <summary>Profile photo plus documents of a resident (what an admin sees when reviewing a registration).</summary>
public sealed record ResidentFilesDto(string? PhotoUrl, IReadOnlyCollection<ResidentDocumentDto> Documents);

/// <summary>Uploading, attaching and listing files. Callers check who may do what; this checks the files themselves.</summary>
public sealed class FileService(ResidentDbContext db, IFileStorage storage, FileLinks links, StorageOptions options, TimeProvider clock)
{
    private readonly FileAttachments attachments = new(db, clock);

    /// <summary>Unattached uploads per user per day: stops anyone filling the disk.</summary>
    public const int DailyUploadLimit = 100;

    private static readonly (string ContentType, string Extension, byte[] Magic, int Offset)[] Signatures =
    [
        ("image/jpeg", ".jpg", [0xFF, 0xD8, 0xFF], 0),
        ("image/png", ".png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], 0),
        ("image/webp", ".webp", "WEBP"u8.ToArray(), 8),
        ("application/pdf", ".pdf", "%PDF-"u8.ToArray(), 0),
    ];

    public string? Url(Guid? fileId) => links.Url(fileId);

    /// <summary>
    /// Stores an upload. The type is taken from the file's content (JPEG, PNG, WebP, or PDF for documents), never from
    /// its name or the browser, so a renamed file cannot slip through.
    /// </summary>
    public async Task<(UploadedFileDto? File, string? Error)> UploadAsync(
        Stream content,
        long length,
        string? fileName,
        string purpose,
        Guid user,
        CancellationToken ct
    )
    {
        purpose = purpose.Trim().ToUpperInvariant();
        if (!FilePurposes.All.Contains(purpose))
            return (null, "Unknown upload purpose.");
        if (length <= 0)
            return (null, "The file is empty.");
        if (length > options.MaxUploadBytes)
            return (null, $"The file is too large. The limit is {options.MaxUploadBytes / (1024 * 1024)} MB.");
        var since = clock.GetUtcNow().AddDays(-1);
        if (await db.StoredFiles.CountAsync(x => x.CreatedBy == user && x.CreatedAt > since, ct) >= DailyUploadLimit)
            return (null, "Too many uploads today. Try again tomorrow.");

        // Buffer so the type can be checked before anything is written. Uploads are small (10 MB by default).
        using var buffer = new MemoryStream((int)Math.Min(length, options.MaxUploadBytes));
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > options.MaxUploadBytes)
            return (null, $"The file is too large. The limit is {options.MaxUploadBytes / (1024 * 1024)} MB.");
        var type = Sniff(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        if (type is null || type.Value.ContentType == "application/pdf" && !FilePurposes.AllowsPdf(purpose))
            return (null, FilePurposes.AllowsPdf(purpose) ? "Upload a JPG, PNG, WebP image or a PDF." : "Upload a JPG, PNG or WebP image.");

        var now = clock.GetUtcNow();
        var file = new StoredFile
        {
            Purpose = purpose,
            FileName = CleanName(fileName, type.Value.Extension),
            ContentType = type.Value.ContentType,
            SizeBytes = buffer.Length,
            CreatedBy = user,
            CreatedAt = now,
        };
        file.StorageKey = $"{purpose.ToLowerInvariant().Replace('_', '-')}/{now:yyyy}/{now:MM}/{file.Id:N}{type.Value.Extension}";
        buffer.Position = 0;
        await storage.SaveAsync(file.StorageKey, buffer, file.ContentType, ct);
        db.StoredFiles.Add(file);
        await db.SaveChangesAsync(ct);
        return (new(file.Id, file.Purpose, file.FileName, file.ContentType, file.SizeBytes, links.Url(file.Id)!), null);
    }

    public Task<StoredFile?> AttachAsync(Guid fileId, string purpose, Guid user, Guid ownerId, CancellationToken ct) =>
        attachments.AttachAsync(fileId, purpose, user, ownerId, ct);

    public Task<(Guid? PhotoId, string? Error)> ReplacePhotoAsync(
        Guid? current,
        Guid? requested,
        bool remove,
        string purpose,
        Guid user,
        Guid ownerId,
        CancellationToken ct
    ) => attachments.ReplacePhotoAsync(current, requested, remove, purpose, user, ownerId, ct);

    // ---------- Profile photo (owner = user id) ----------

    public async Task<string?> ProfilePhotoUrlAsync(Guid userId, CancellationToken ct) =>
        links.Url(await ProfilePhotoIdAsync(userId, ct));

    private Task<Guid?> ProfilePhotoIdAsync(Guid userId, CancellationToken ct) =>
        db
            .StoredFiles.Where(x => x.Purpose == FilePurposes.ProfilePhoto && x.OwnerId == userId && x.IsActive)
            .OrderByDescending(x => x.AttachedAt)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<(string? Url, string? Error)> SetProfilePhotoAsync(Guid userId, Guid? fileId, CancellationToken ct)
    {
        var current = await ProfilePhotoIdAsync(userId, ct);
        var (photo, error) = await ReplacePhotoAsync(current, fileId, fileId is null, FilePurposes.ProfilePhoto, userId, userId, ct);
        if (error is not null)
            return (null, error);
        await db.SaveChangesAsync(ct);
        return (links.Url(photo), null);
    }

    // ---------- Resident documents (owner = resident profile id) ----------

    public async Task<ResidentFilesDto> ResidentFilesAsync(Guid residentId, Guid? userId, CancellationToken ct)
    {
        var docs = await db
            .StoredFiles.AsNoTracking()
            .Where(x => x.Purpose == FilePurposes.ResidentDocument && x.OwnerId == residentId && x.IsActive)
            .OrderByDescending(x => x.AttachedAt)
            .ToListAsync(ct);
        return new(
            userId is { } u ? await ProfilePhotoUrlAsync(u, ct) : null,
            docs.Select(x => new ResidentDocumentDto(
                    x.Id,
                    x.DocumentType ?? DocumentTypes.Other,
                    x.FileName,
                    x.ContentType,
                    x.SizeBytes,
                    x.AttachedAt ?? x.CreatedAt,
                    links.Url(x.Id)!
                ))
                .ToArray()
        );
    }

    public async Task<string?> AddDocumentAsync(Guid residentId, Guid fileId, string documentType, Guid user, CancellationToken ct)
    {
        documentType = documentType.Trim().ToUpperInvariant();
        if (!DocumentTypes.All.Contains(documentType))
            return "Choose a valid document type.";
        if (await db.StoredFiles.CountAsync(x => x.Purpose == FilePurposes.ResidentDocument && x.OwnerId == residentId && x.IsActive, ct) >= 20)
            return "A resident can have at most 20 documents. Remove one first.";
        var file = await AttachAsync(fileId, FilePurposes.ResidentDocument, user, residentId, ct);
        if (file is null)
            return "The document was not found. Upload it again.";
        file.DocumentType = documentType;
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<bool> RemoveDocumentAsync(Guid residentId, Guid documentId, Guid user, CancellationToken ct)
    {
        var file = await db.StoredFiles.SingleOrDefaultAsync(
            x => x.Id == documentId && x.OwnerId == residentId && x.Purpose == FilePurposes.ResidentDocument && x.IsActive,
            ct
        );
        if (file is null)
            return false;
        file.IsActive = false;
        file.UpdatedAt = clock.GetUtcNow();
        file.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return true;
    }

    // ---------- Helpers ----------

    internal static (string ContentType, string Extension)? Sniff(ReadOnlySpan<byte> head)
    {
        foreach (var (contentType, extension, magic, offset) in Signatures)
            if (head.Length >= offset + magic.Length && head.Slice(offset, magic.Length).SequenceEqual(magic))
                // WebP is RIFF....WEBP: also check the RIFF header.
                if (contentType != "image/webp" || head[..4].SequenceEqual("RIFF"u8))
                    return (contentType, extension);
        return null;
    }

    /// <summary>A safe display name: no folders or odd characters, at most 100 characters, with the real extension.</summary>
    internal static string CleanName(string? name, string extension)
    {
        var baseName = Path.GetFileNameWithoutExtension(Path.GetFileName((name ?? string.Empty).Replace('\\', '/')));
        var clean = new string(baseName.Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '.' or '(' or ')').ToArray()).Trim();
        if (clean.Length == 0)
            clean = "file";
        if (clean.Length > 90)
            clean = clean[..90];
        return clean + extension;
    }
}
