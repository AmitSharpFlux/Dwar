using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Email;

/// <summary>
/// Emails the resident when their registration is approved or rejected, in the language of their app (the language of
/// their most recently used phone; English when they have none). Texts are in notification-texts.json.
/// </summary>
public sealed class RegistrationEmails(ResidentDbContext db, NotificationTexts texts, EmailOptions options)
{
    public async Task QueueAsync(ResidentProfile resident, string status, string? reason, Guid actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(resident.Email) || status is not ("APPROVED" or "REJECTED"))
            return;
        var language = resident.UserId is { } user
            ? await db
                .DeviceTokens.Where(x => x.UserId == user && x.IsActive)
                .OrderByDescending(x => x.LastSeenAt)
                .Select(x => x.Language)
                .FirstOrDefaultAsync(ct)
            : null;
        var lang = NotificationTexts.NormalizeLanguage(language);
        var name = $"{resident.FirstName} {resident.LastName}".Trim();
        var args = new Dictionary<string, string> { ["name"] = resident.FirstName, ["reason"] = reason ?? string.Empty };
        string T(string key) => texts.Render(key, args, lang);

        var approved = status == "APPROVED";
        var title = T(approved ? "Registration approved" : "Registration rejected");
        var paragraphs = new List<string>
        {
            T("Hello {{name}},"),
            T(approved ? "Your registration was approved. Welcome!" : "Your registration was rejected. Reason: {{reason}}"),
            T(
                approved
                    ? "You can now use the Dwar app to approve visitors, create gate passes and manage your daily help."
                    : "You can correct your details and submit the registration again from the Dwar app."
            ),
        };
        var email = EmailComposer.Compose(
            resident.Email,
            name,
            approved ? "registration.approved" : "registration.rejected",
            $"Dwar · {title}",
            title,
            paragraphs,
            T("Open Dwar"),
            options.AppUrl,
            T("You received this email because you registered as a resident on Dwar.")
        );
        email.CreatedBy = actor;
        db.EmailMessages.Add(email);
    }
}
