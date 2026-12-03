using Dwar.Resident.Api.Common;

namespace Dwar.Resident.Api.Modules.Email;

/// <summary>
/// An email waiting to be sent or already sent. Emails are written here in the same transaction as the change that
/// causes them, then sent by <see cref="EmailWorker"/>, so a slow or broken mail server never fails a request and a
/// failed send is retried.
/// </summary>
public sealed class EmailMessage : AuditableEntity
{
    public string ToAddress { get; set; } = string.Empty;
    public string? ToName { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;

    /// <summary>What kind of email this is (e.g. "registration.approved"), for support and reports.</summary>
    public string Template { get; set; } = string.Empty;

    public DateTimeOffset? SentAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public string? LastError { get; set; }

    /// <summary>Stored files (e.g. a bill or receipt PDF) attached when the email is sent; comma-separated ids.</summary>
    public string? AttachmentFileIds { get; set; }
}
