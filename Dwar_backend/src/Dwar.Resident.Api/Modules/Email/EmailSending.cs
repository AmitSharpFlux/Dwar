using System.Net;
using System.Text;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace Dwar.Resident.Api.Modules.Email;

/// <summary>
/// "Email" settings. Put the SMTP password in user-secrets / environment variables, never in git.
/// With no Host set, emails are not sent but saved as .eml files in PickupFolder (open them with Outlook or any mail
/// app), so everything can be tried without a mail server.
/// </summary>
public sealed class EmailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;

    /// <summary>StartTls (port 587, most providers), SslOnConnect (port 465) or None (local test servers).</summary>
    public string Security { get; set; } = "StartTls";

    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "no-reply@dwar.local";
    public string FromName { get; set; } = "Dwar";

    /// <summary>Address of the web app, for links in emails (e.g. https://app.example.com).</summary>
    public string AppUrl { get; set; } = "http://localhost:5173";

    public string PickupFolder { get; set; } = "App_Data/emails";

    public bool SmtpConfigured => !string.IsNullOrWhiteSpace(Host);
}

public interface IEmailTransport
{
    Task SendAsync(MimeMessage message, CancellationToken ct);
}

/// <summary>Sends through an SMTP server (Gmail/Google Workspace, Microsoft 365, Amazon SES, SendGrid, …).</summary>
public sealed class SmtpEmailTransport(EmailOptions options) : IEmailTransport
{
    public async Task SendAsync(MimeMessage message, CancellationToken ct)
    {
        using var client = new SmtpClient { Timeout = 30_000 };
        var security = options.Security.ToLowerInvariant() switch
        {
            "sslonconnect" or "ssl" => SecureSocketOptions.SslOnConnect,
            "none" => SecureSocketOptions.None,
            _ => SecureSocketOptions.StartTls,
        };
        await client.ConnectAsync(options.Host, options.Port, security, ct);
        if (!string.IsNullOrWhiteSpace(options.Username))
            await client.AuthenticateAsync(options.Username, options.Password ?? string.Empty, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}

/// <summary>Used when no SMTP server is set: saves each email as an .eml file instead of sending it.</summary>
public sealed class PickupFolderEmailTransport(EmailOptions options, IHostEnvironment env, ILogger<PickupFolderEmailTransport> logger)
    : IEmailTransport
{
    public async Task SendAsync(MimeMessage message, CancellationToken ct)
    {
        var folder = Path.IsPathRooted(options.PickupFolder) ? options.PickupFolder : Path.Combine(env.ContentRootPath, options.PickupFolder);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.eml");
        await message.WriteToAsync(path, ct);
        logger.LogInformation("Email:Host is not set, so the email \"{Subject}\" was saved to {Path} instead of being sent", message.Subject, path);
    }
}

/// <summary>Sends queued emails every few seconds; failures are retried after 1, 5, 15 and 60 minutes.</summary>
public sealed class EmailWorker(IServiceScopeFactory scopes, ILogger<EmailWorker> logger) : BackgroundService
{
    public const int MaxAttempts = 5;
    private static readonly TimeSpan[] Backoff = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromHours(1)];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await SendPendingAsync(
                    scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ResidentDbContext>(),
                    scope.ServiceProvider.GetRequiredService<IEmailTransport>(),
                    scope.ServiceProvider.GetRequiredService<EmailOptions>(),
                    scope.ServiceProvider.GetRequiredService<TimeProvider>(),
                    logger,
                    stoppingToken,
                    scope.ServiceProvider.GetService<Files.Services.IFileStorage>()
                );
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "Email sending cycle failed");
            }
        }
    }

    public static async Task<int> SendPendingAsync(
        Infrastructure.Persistence.ResidentDbContext db,
        IEmailTransport transport,
        EmailOptions options,
        TimeProvider clock,
        ILogger logger,
        CancellationToken ct,
        Files.Services.IFileStorage? storage = null
    )
    {
        var now = clock.GetUtcNow();
        var pending = await db
            .EmailMessages.Where(x => x.SentAt == null && x.IsActive && x.Attempts < MaxAttempts && (x.NextAttemptAt == null || x.NextAttemptAt <= now))
            .OrderBy(x => x.CreatedAt)
            .Take(20)
            .ToListAsync(ct);
        var sent = 0;
        foreach (var email in pending)
        {
            try
            {
                await transport.SendAsync(EmailComposer.ToMime(email, options, await AttachmentsAsync(db, storage, email, ct)), ct);
                email.SentAt = clock.GetUtcNow();
                email.LastError = null;
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                email.Attempts++;
                email.LastError = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
                email.NextAttemptAt = now + Backoff[Math.Min(email.Attempts - 1, Backoff.Length - 1)];
                logger.LogWarning("Email {Id} to {To} failed (attempt {Attempt}): {Error}", email.Id, MaskAddress(email.ToAddress), email.Attempts, ex.Message);
            }
            email.UpdatedAt = clock.GetUtcNow();
            // Save after each email so a crash never sends the same email twice.
            await db.SaveChangesAsync(ct);
        }
        return sent;
    }

    /// <summary>The email's attached files (name, type, bytes). A missing file fails the send so it is retried.</summary>
    private static async Task<List<(string Name, string ContentType, byte[] Bytes)>> AttachmentsAsync(
        Infrastructure.Persistence.ResidentDbContext db,
        Files.Services.IFileStorage? storage,
        EmailMessage email,
        CancellationToken ct
    )
    {
        var result = new List<(string, string, byte[])>();
        if (string.IsNullOrWhiteSpace(email.AttachmentFileIds) || storage is null)
            return result;
        var ids = email.AttachmentFileIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray();
        var files = await db.StoredFiles.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync(ct);
        foreach (var file in files)
        {
            await using var stream = await storage.OpenReadAsync(file.StorageKey, ct) ?? throw new IOException($"Attachment {file.Id} is missing.");
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, ct);
            result.Add((file.FileName, file.ContentType, buffer.ToArray()));
        }
        return result;
    }

    private static string MaskAddress(string address)
    {
        var at = address.IndexOf('@');
        return at <= 1 ? "***" : $"{address[0]}***{address[at..]}";
    }
}

/// <summary>Builds the emails: a simple branded layout that works in every mail app, plus a plain-text version.</summary>
public static class EmailComposer
{
    public static EmailMessage Compose(
        string toAddress,
        string? toName,
        string template,
        string subject,
        string heading,
        IReadOnlyList<string> paragraphs,
        string? buttonText,
        string? buttonUrl,
        string footer
    )
    {
        var html = new StringBuilder();
        html.Append("<!doctype html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"></head>");
        html.Append("<body style=\"margin:0;padding:0;background:#f3f5f9;font-family:'Segoe UI',Roboto,'Noto Sans Devanagari',Arial,sans-serif;color:#1f2937\">");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background:#f3f5f9;padding:24px 12px\"><tr><td align=\"center\">");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:560px;background:#ffffff;border-radius:12px;overflow:hidden\">");
        html.Append("<tr><td style=\"background:#1e3a8a;padding:18px 28px;color:#ffffff;font-size:20px;font-weight:700;letter-spacing:.5px\">Dwar</td></tr>");
        html.Append("<tr><td style=\"padding:28px\">");
        html.Append($"<h1 style=\"margin:0 0 16px;font-size:22px;line-height:1.3;color:#111827\">{E(heading)}</h1>");
        foreach (var p in paragraphs)
            html.Append($"<p style=\"margin:0 0 14px;font-size:15px;line-height:1.6\">{E(p)}</p>");
        if (buttonText is not null && buttonUrl is not null)
        {
            html.Append("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:22px 0\"><tr><td style=\"background:#1e40af;border-radius:8px\">");
            html.Append($"<a href=\"{E(buttonUrl)}\" style=\"display:inline-block;padding:12px 24px;color:#ffffff;font-size:15px;font-weight:600;text-decoration:none\">{E(buttonText)}</a>");
            html.Append("</td></tr></table>");
            html.Append($"<p style=\"margin:0 0 14px;font-size:12px;line-height:1.5;color:#6b7280;word-break:break-all\">{E(buttonUrl)}</p>");
        }
        html.Append("</td></tr>");
        html.Append($"<tr><td style=\"padding:16px 28px;background:#f9fafb;color:#6b7280;font-size:12px;line-height:1.5\">{E(footer)}</td></tr>");
        html.Append("</table></td></tr></table></body></html>");

        var text = new StringBuilder();
        text.AppendLine(heading).AppendLine();
        foreach (var p in paragraphs)
            text.AppendLine(p).AppendLine();
        if (buttonText is not null && buttonUrl is not null)
            text.AppendLine($"{buttonText}: {buttonUrl}").AppendLine();
        text.AppendLine("--").AppendLine(footer);

        return new EmailMessage
        {
            ToAddress = toAddress,
            ToName = toName,
            Template = template,
            Subject = subject,
            HtmlBody = html.ToString(),
            TextBody = text.ToString(),
        };
    }

    public static MimeMessage ToMime(
        EmailMessage email,
        EmailOptions options,
        IReadOnlyCollection<(string Name, string ContentType, byte[] Bytes)>? attachments = null
    )
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        message.To.Add(new MailboxAddress(email.ToName ?? string.Empty, email.ToAddress));
        message.Subject = email.Subject;
        // Lets mail servers recognise a retried email as the same one.
        message.MessageId = $"{email.Id:N}@dwar";
        var body = new BodyBuilder { HtmlBody = email.HtmlBody, TextBody = email.TextBody };
        foreach (var (name, contentType, bytes) in attachments ?? [])
            body.Attachments.Add(name, bytes, ContentType.Parse(contentType));
        message.Body = body.ToMessageBody();
        return message;
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);
}
