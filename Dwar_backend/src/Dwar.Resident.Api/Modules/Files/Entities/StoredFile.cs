using Dwar.Resident.Api.Common;

namespace Dwar.Resident.Api.Modules.Files.Entities;

/// <summary>What an uploaded file is for. Decides which file types are accepted and where it can be attached.</summary>
public static class FilePurposes
{
    public const string VisitorPhoto = "VISITOR_PHOTO";
    public const string DailyHelpPhoto = "DAILY_HELP_PHOTO";
    public const string ProfilePhoto = "PROFILE_PHOTO";
    public const string ResidentDocument = "RESIDENT_DOCUMENT";
    public const string HelpdeskAttachment = "HELPDESK_ATTACHMENT";

    /// <summary>Bill and receipt PDFs made by the server (never uploaded by users).</summary>
    public const string BillingDocument = "BILLING_DOCUMENT";

    public static readonly HashSet<string> All = [VisitorPhoto, DailyHelpPhoto, ProfilePhoto, ResidentDocument, HelpdeskAttachment];

    /// <summary>Photos must be images; documents and helpdesk attachments may also be PDFs.</summary>
    public static bool AllowsPdf(string purpose) => purpose is ResidentDocument or HelpdeskAttachment;
}

public static class DocumentTypes
{
    public const string IdProof = "ID_PROOF";
    public const string AddressProof = "ADDRESS_PROOF";
    public const string Agreement = "AGREEMENT";
    public const string Other = "OTHER";

    public static readonly HashSet<string> All = [IdProof, AddressProof, Agreement, Other];
}

/// <summary>
/// An uploaded image or PDF. The bytes live in the file storage (local disk now, S3 later) under <see cref="StorageKey"/>;
/// this row holds what it is and what it belongs to. A file is uploaded first (OwnerId null) and then attached to a
/// visit, daily help, resident or user; unattached uploads are deleted after a day.
/// </summary>
public sealed class StoredFile : AuditableEntity
{
    public string Purpose { get; set; } = string.Empty;

    /// <summary>The visit, daily help, resident profile or user (profile photo) the file belongs to.</summary>
    public Guid? OwnerId { get; set; }

    public DateTimeOffset? AttachedAt { get; set; }

    /// <summary>Resident documents only: ID_PROOF, ADDRESS_PROOF, AGREEMENT or OTHER.</summary>
    public string? DocumentType { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string StorageKey { get; set; } = string.Empty;
}
