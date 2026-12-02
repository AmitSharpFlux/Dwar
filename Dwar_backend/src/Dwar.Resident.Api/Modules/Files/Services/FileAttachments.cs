using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Files.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Files.Services;

/// <summary>Links uploaded files to what they belong to. Changes are saved with the caller's SaveChanges.</summary>
public sealed class FileAttachments(ResidentDbContext db, TimeProvider clock)
{
    /// <summary>
    /// Attaches a file the user uploaded to its owner (visit, daily help, resident, user). Only the uploader can attach,
    /// only once, and only for the purpose it was uploaded for. Saved with the caller's SaveChanges.
    /// </summary>
    public async Task<StoredFile?> AttachAsync(Guid fileId, string purpose, Guid user, Guid ownerId, CancellationToken ct)
    {
        var file = await db.StoredFiles.SingleOrDefaultAsync(
            x => x.Id == fileId && x.Purpose == purpose && x.CreatedBy == user && x.OwnerId == null && x.IsActive,
            ct
        );
        if (file is null)
            return null;
        file.OwnerId = ownerId;
        file.AttachedAt = clock.GetUtcNow();
        return file;
    }

    /// <summary>
    /// Sets or replaces a photo on a record. Returns the photo id to store, or an error when the new file cannot be used.
    /// <paramref name="requested"/> null keeps the current photo; <paramref name="remove"/> clears it.
    /// </summary>
    public async Task<(Guid? PhotoId, string? Error)> ReplacePhotoAsync(
        Guid? current,
        Guid? requested,
        bool remove,
        string purpose,
        Guid user,
        Guid ownerId,
        CancellationToken ct
    )
    {
        if (requested is null || requested == current)
            return remove ? (await Retire(current, user, ct), null) : (current, null);
        if (await AttachAsync(requested.Value, purpose, user, ownerId, ct) is null)
            return (current, "The photo was not found. Upload it again.");
        await Retire(current, user, ct);
        return (requested, null);
    }

    private async Task<Guid?> Retire(Guid? fileId, Guid user, CancellationToken ct)
    {
        if (fileId is { } id && await db.StoredFiles.SingleOrDefaultAsync(x => x.Id == id, ct) is { IsActive: true } old)
        {
            old.IsActive = false;
            old.UpdatedAt = clock.GetUtcNow();
            old.UpdatedBy = user;
        }
        return null;
    }

}
