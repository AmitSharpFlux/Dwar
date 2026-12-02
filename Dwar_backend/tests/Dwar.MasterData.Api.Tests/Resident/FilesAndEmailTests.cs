using System.Text;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Files.Entities;
using Dwar.Resident.Api.Modules.Files.Services;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Notifications.Entities;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Dwar.Resident.Api.Modules.Residents.Repositories;
using Dwar.Resident.Api.Modules.Residents.Services;
using Dwar.Resident.Api.Modules.Units.Entities;
using Dwar.Resident.Api.Modules.Units.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests.Resident;

/// <summary>Uploads (type checks, signed links, attaching, clean-up), visitor photos and registration emails.</summary>
public sealed class FilesAndEmailTests : IDisposable
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 16, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1];
    private static readonly byte[] Pdf = "%PDF-1.7\n1 0 obj\n"u8.ToArray();

    private readonly ResidentDbContext db = new(
        new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
    );
    private readonly ManualClock clock = new(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly string folder = Path.Combine(Path.GetTempPath(), "dwar-files-" + Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage storage;
    private readonly FileLinks links;
    private readonly FileService files;
    private readonly Guid guard = Guid.NewGuid();
    private readonly Guid priya = Guid.NewGuid();
    private readonly CancellationToken ct = CancellationToken.None;

    public FilesAndEmailTests()
    {
        var options = new StorageOptions { LocalRoot = folder };
        storage = new LocalFileStorage(options, Substitute.For<IHostEnvironment>());
        links = FileLinks.ForTests(clock);
        files = new FileService(db, storage, links, options, clock);
    }

    public void Dispose()
    {
        db.Dispose();
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
    }

    private Task<(UploadedFileDto? File, string? Error)> Upload(byte[] bytes, string purpose, Guid user, string name = "photo.jpg") =>
        files.UploadAsync(new MemoryStream(bytes), bytes.Length, name, purpose, user, ct);

    [Fact]
    public async Task Upload_AcceptsImagesAndPdfDocuments_ByContentNotByName()
    {
        var (photo, error) = await Upload(Jpeg, FilePurposes.VisitorPhoto, guard, "C:\\fakepath\\../../evil name<>.png");
        Assert.Null(error);
        Assert.Equal("image/jpeg", photo!.ContentType);
        Assert.Equal("evil name.jpg", photo.FileName);
        var stored = await db.StoredFiles.SingleAsync();
        Assert.StartsWith("visitor-photo/2026/12/", stored.StorageKey);
        await using (var saved = await storage.OpenReadAsync(stored.StorageKey, ct))
            Assert.Equal(Jpeg.Length, saved!.Length);

        var (doc, docError) = await Upload(Pdf, FilePurposes.ResidentDocument, priya, "agreement.pdf");
        Assert.Null(docError);
        Assert.Equal("application/pdf", doc!.ContentType);
    }

    [Fact]
    public async Task Upload_RejectsPdfPhotos_RenamedFiles_EmptyAndOversizedFiles()
    {
        Assert.Equal("Upload a JPG, PNG or WebP image.", (await Upload(Pdf, FilePurposes.ProfilePhoto, priya, "me.jpg")).Error);
        Assert.NotNull((await Upload(Encoding.UTF8.GetBytes("<script>alert(1)</script>"), FilePurposes.ResidentDocument, priya, "id.pdf")).Error);
        Assert.Equal("The file is empty.", (await Upload([], FilePurposes.ProfilePhoto, priya)).Error);
        var big = new byte[11 * 1024 * 1024];
        Jpeg.CopyTo(big, 0);
        Assert.StartsWith("The file is too large", (await Upload(big, FilePurposes.ProfilePhoto, priya)).Error);
        Assert.Equal("Unknown upload purpose.", (await Upload(Jpeg, "ANYTHING", priya)).Error);
        Assert.Empty(db.StoredFiles);
    }

    [Fact]
    public void Links_AreSigned_StableForHours_AndExpire()
    {
        var id = Guid.NewGuid();
        var url = links.Url(id)!;
        Assert.StartsWith($"/api/resident/files/{id}/content?exp=", url);
        var query = System.Web.HttpUtility.ParseQueryString(url[(url.IndexOf('?') + 1)..]);
        var exp = long.Parse(query["exp"]!);
        Assert.True(links.IsValid(id, exp, query["sig"]));
        Assert.False(links.IsValid(Guid.NewGuid(), exp, query["sig"]));
        Assert.False(links.IsValid(id, exp + 1, query["sig"]));
        Assert.False(links.IsValid(id, exp, null));

        // The same link for a few hours, so the apps can cache images.
        clock.Now = clock.Now.AddHours(1);
        Assert.Equal(url, links.Url(id));
        clock.Now = clock.Now.AddDays(2);
        Assert.False(links.IsValid(id, exp, query["sig"]));
    }

    [Fact]
    public async Task OnlyTheUploader_CanAttachAFile_Once_ForItsPurpose()
    {
        var (photo, _) = await Upload(Jpeg, FilePurposes.DailyHelpPhoto, priya);
        var attachments = new FileAttachments(db, clock);
        Assert.Null(await attachments.AttachAsync(photo!.Id, FilePurposes.DailyHelpPhoto, guard, Guid.NewGuid(), ct));
        Assert.Null(await attachments.AttachAsync(photo.Id, FilePurposes.ProfilePhoto, priya, priya, ct));
        Assert.NotNull(await attachments.AttachAsync(photo.Id, FilePurposes.DailyHelpPhoto, priya, Guid.NewGuid(), ct));
        await db.SaveChangesAsync();
        Assert.Null(await attachments.AttachAsync(photo.Id, FilePurposes.DailyHelpPhoto, priya, Guid.NewGuid(), ct));
    }

    [Fact]
    public async Task ProfilePhoto_ReplacesTheOldOne()
    {
        var (first, _) = await Upload(Jpeg, FilePurposes.ProfilePhoto, priya);
        var (second, _) = await Upload(Jpeg, FilePurposes.ProfilePhoto, priya);
        Assert.NotNull((await files.SetProfilePhotoAsync(priya, first!.Id, ct)).Url);
        var (url, error) = await files.SetProfilePhotoAsync(priya, second!.Id, ct);
        Assert.Null(error);
        Assert.Contains(second.Id.ToString(), url);
        Assert.False((await db.StoredFiles.SingleAsync(x => x.Id == first.Id)).IsActive);
        Assert.Contains(second.Id.ToString(), await files.ProfilePhotoUrlAsync(priya, ct));

        await files.SetProfilePhotoAsync(priya, null, ct);
        Assert.Null(await files.ProfilePhotoUrlAsync(priya, ct));
    }

    [Fact]
    public async Task ResidentDocuments_CanBeAddedListedAndRemoved()
    {
        var resident = Guid.NewGuid();
        var (doc, _) = await Upload(Pdf, FilePurposes.ResidentDocument, priya, "rent agreement.pdf");
        Assert.Equal("Choose a valid document type.", await files.AddDocumentAsync(resident, doc!.Id, "PASSPORT_SCAN", priya, ct));
        Assert.Null(await files.AddDocumentAsync(resident, doc.Id, "agreement", priya, ct));
        var list = await files.ResidentFilesAsync(resident, null, ct);
        var item = Assert.Single(list.Documents);
        Assert.Equal(DocumentTypes.Agreement, item.DocumentType);
        Assert.Equal("rent agreement.pdf", item.FileName);
        Assert.True(await files.RemoveDocumentAsync(resident, doc.Id, priya, ct));
        Assert.Empty((await files.ResidentFilesAsync(resident, null, ct)).Documents);
    }

    [Fact]
    public async Task CleanUp_DeletesUnattachedUploadsAfterADay_AndRemovedFilesAfterAWeek()
    {
        var (unused, _) = await Upload(Jpeg, FilePurposes.VisitorPhoto, guard);
        var (kept, _) = await Upload(Jpeg, FilePurposes.ProfilePhoto, priya);
        await files.SetProfilePhotoAsync(priya, kept!.Id, ct);
        var unusedKey = (await db.StoredFiles.SingleAsync(x => x.Id == unused!.Id)).StorageKey;

        Assert.Equal(0, await FileCleanupService.CleanAsync(db, storage, clock.Now.AddHours(23), ct));
        Assert.Equal(1, await FileCleanupService.CleanAsync(db, storage, clock.Now.AddHours(25), ct));
        Assert.Null(await storage.OpenReadAsync(unusedKey, ct));
        Assert.Equal(kept.Id, (await db.StoredFiles.SingleAsync()).Id);

        await files.SetProfilePhotoAsync(priya, null, ct);
        Assert.Equal(0, await FileCleanupService.CleanAsync(db, storage, clock.Now.AddDays(6), ct));
        Assert.Equal(1, await FileCleanupService.CleanAsync(db, storage, clock.Now.AddDays(8), ct));
    }

    [Fact]
    public async Task GuardPhoto_IsAttachedToTheVisit_AndShownToTheResident()
    {
        var external = Substitute.For<IExternalDirectory>();
        external.OrganizationAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        external.CommunityAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        var desk = new GateDeskService(db, external, new GateSupport(db, clock, links));
        var (org, community) = (Guid.NewGuid(), Guid.NewGuid());
        var unit = new ResidentialUnit
        {
            OrganizationId = org,
            CommunityId = community,
            UnitNumber = "A-101",
            UnitTypeId = Guid.NewGuid(),
            OccupancyStatusId = Guid.NewGuid(),
        };
        db.Units.Add(unit);
        await db.SaveChangesAsync();
        WalkInRequest Request(Guid? photo) =>
            new()
            {
                OrganizationId = org,
                CommunityId = community,
                UnitId = unit.Id,
                VisitorType = VisitorTypes.Guest,
                VisitorName = "Rahul",
                PhotoFileId = photo,
            };

        // Someone else's upload cannot be used.
        var (notMine, _) = await Upload(Jpeg, FilePurposes.VisitorPhoto, priya);
        var refused = await desk.WalkInAsync(Request(notMine!.Id), guard, ct);
        Assert.False(refused.Ok);

        var (photo, _) = await Upload(Jpeg, FilePurposes.VisitorPhoto, guard);
        var visit = await desk.WalkInAsync(Request(photo!.Id), guard, ct);
        Assert.True(visit.Ok, visit.Message);
        Assert.Contains(photo.Id.ToString(), visit.Value!.PhotoUrl);
        var stored = await db.StoredFiles.SingleAsync(x => x.Id == photo.Id);
        Assert.Equal(visit.Value.Id, stored.OwnerId);
        Assert.Null((await desk.WalkInAsync(Request(null), guard, ct)).Value!.PhotoUrl);
    }

    [Fact]
    public async Task ApprovingARegistration_EmailsTheResident_InTheirAppLanguage()
    {
        var (org, community) = (Guid.NewGuid(), Guid.NewGuid());
        var resident = new ResidentProfile
        {
            UserId = priya,
            FirstName = "Priya",
            LastName = "Sharma",
            Email = "priya@example.com",
            ResidentTypeId = Guid.NewGuid(),
        };
        db.Residents.Add(resident);
        db.ResidentCommunityScopes.Add(
            new ResidentCommunityScope
            {
                Resident = resident,
                OrganizationId = org,
                CommunityId = community,
                ApprovalStatusId = Guid.NewGuid(),
                ApprovalStatusCode = "PENDING",
            }
        );
        db.DeviceTokens.Add(
            new DeviceToken
            {
                UserId = priya,
                Token = "token-priya-marathi-phone-0",
                Language = "mr",
                LastSeenAt = clock.Now,
            }
        );
        await db.SaveChangesAsync();
        var external = Substitute.For<IExternalDirectory>();
        external.OrganizationAccessibleAsync(org, Arg.Any<CancellationToken>()).Returns(true);
        external.CommunityAccessibleAsync(community, Arg.Any<CancellationToken>()).Returns(true);
        var service = new ResidentService(
            new ResidentRepository(db),
            new UnitRepository(db),
            external,
            new UnitOfWork(db),
            new RegistrationEmails(db, NotificationTexts.Shared, new EmailOptions { AppUrl = "https://app.example.com" })
        );

        Assert.True(await service.TransitionAsync(resident.Id, org, community, "APPROVE", null, guard, ct));

        var email = await db.EmailMessages.SingleAsync();
        Assert.Equal("priya@example.com", email.ToAddress);
        Assert.Equal("registration.approved", email.Template);
        Assert.Equal("Dwar · नोंदणी मंजूर", email.Subject);
        Assert.Contains("नमस्कार Priya,", email.TextBody);
        Assert.Contains("https://app.example.com", email.HtmlBody);

        // Deactivating later sends nothing.
        Assert.True(await service.TransitionAsync(resident.Id, org, community, "DEACTIVATE", null, guard, ct));
        Assert.Equal(1, await db.EmailMessages.CountAsync());
    }

    [Fact]
    public async Task EmailWorker_SendsQueuedEmails_AndRetriesFailures()
    {
        var email = EmailComposer.Compose("a@example.com", "A <b>", "test", "Subject", "Heading <x>", ["Hi & bye"], "Open", "https://x.test/?a=1&b=2", "Footer");
        db.EmailMessages.Add(email);
        await db.SaveChangesAsync();
        Assert.Contains("Heading &lt;x&gt;", email.HtmlBody);
        Assert.Contains("Hi &amp; bye", email.HtmlBody);

        var transport = Substitute.For<IEmailTransport>();
        transport.SendAsync(Arg.Any<MimeMessage>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(new IOException("mail server down")));
        var options = new EmailOptions();
        Assert.Equal(0, await EmailWorker.SendPendingAsync(db, transport, options, clock, NullLogger.Instance, ct));
        Assert.Equal(1, email.Attempts);
        Assert.Equal("mail server down", email.LastError);

        // Not retried before the back-off.
        transport.SendAsync(Arg.Any<MimeMessage>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        Assert.Equal(0, await EmailWorker.SendPendingAsync(db, transport, options, clock, NullLogger.Instance, ct));
        clock.Now = clock.Now.AddMinutes(2);
        Assert.Equal(1, await EmailWorker.SendPendingAsync(db, transport, options, clock, NullLogger.Instance, ct));
        Assert.NotNull(email.SentAt);
        Assert.Equal(0, await EmailWorker.SendPendingAsync(db, transport, options, clock, NullLogger.Instance, ct));
    }
}
