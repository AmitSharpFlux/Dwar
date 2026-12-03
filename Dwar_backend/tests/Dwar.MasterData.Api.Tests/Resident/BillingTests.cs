using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Billing.Dtos;
using Dwar.Resident.Api.Modules.Billing.Entities;
using Dwar.Resident.Api.Modules.Billing.Services;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Files.Entities;
using Dwar.Resident.Api.Modules.Files.Services;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Dwar.Resident.Api.Modules.Units.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests.Resident;

/// <summary>Maintenance billing on the service layer: generating, payments, late fees, reminders and the resident view.</summary>
public sealed class BillingTests : IDisposable
{
    private readonly ResidentDbContext db = new(
        new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
    );
    private readonly IExternalDirectory external = Substitute.For<IExternalDirectory>();

    // 06:00 UTC = 11:30 in India, 2 December 2026.
    private readonly ManualClock clock = new(new DateTimeOffset(2026, 12, 2, 6, 0, 0, TimeSpan.Zero));
    private readonly string folder = Path.Combine(Path.GetTempPath(), "dwar-billing-" + Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage storage;
    private readonly BillingService billing;
    private readonly CancellationToken ct = CancellationToken.None;

    private readonly Guid org = Guid.NewGuid();
    private readonly Guid community = Guid.NewGuid();
    private readonly Guid manager = Guid.NewGuid();
    private readonly Guid priya = Guid.NewGuid();
    private readonly Guid arjun = Guid.NewGuid();
    private readonly Guid flatA101;
    private readonly Guid flatB202;
    private readonly Guid flatNoArea;
    private bool canManage = true;
    private static readonly DateOnly December = new(2026, 12, 1);

    public BillingTests()
    {
        external
            .CommunityPermissionAsync(community, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(c => canManage || c.ArgAt<string>(1) == PermissionCodes.BillingView);
        storage = new LocalFileStorage(new StorageOptions { LocalRoot = folder }, Substitute.For<IHostEnvironment>());
        billing = new BillingService(
            db,
            external,
            new GateSupport(db, clock),
            storage,
            NotificationTexts.Shared,
            new EmailOptions { AppUrl = "https://app.example.com" }
        );
        flatA101 = AddUnit("A-101", 1200);
        flatB202 = AddUnit("B-202", 850.5m);
        flatNoArea = AddUnit("C-303", null);
        AddResident(priya, flatA101, "priya@example.com");
        AddResident(arjun, flatB202, null);
        db.SaveChanges();
    }

    public void Dispose()
    {
        db.Dispose();
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
    }

    private Guid AddUnit(string number, decimal? area)
    {
        var unit = new ResidentialUnit
        {
            OrganizationId = org,
            CommunityId = community,
            UnitNumber = number,
            AreaSqFt = area,
            UnitTypeId = Guid.NewGuid(),
            OccupancyStatusId = Guid.NewGuid(),
        };
        db.Units.Add(unit);
        return unit.Id;
    }

    private void AddResident(Guid user, Guid unit, string? email)
    {
        var resident = new ResidentProfile
        {
            UserId = user,
            FirstName = "R" + user.ToString()[..3],
            LastName = "Test",
            Email = email,
            ResidentTypeId = Guid.NewGuid(),
        };
        var scope = new ResidentCommunityScope
        {
            Resident = resident,
            OrganizationId = org,
            CommunityId = community,
            ApprovalStatusId = Guid.NewGuid(),
            ApprovalStatusCode = "APPROVED",
        };
        db.Residents.Add(resident);
        db.ResidentCommunityScopes.Add(scope);
        db.ResidentUnitAssignments.Add(
            new ResidentUnitAssignment
            {
                ResidentScope = scope,
                ResidentId = resident.Id,
                UnitId = unit,
                RelationshipTypeId = Guid.NewGuid(),
                StartDate = new DateOnly(2026, 1, 1),
            }
        );
    }

    private async Task Configure(string lateFeeType = "NONE", decimal lateFee = 0, int grace = 0, bool auto = false)
    {
        var r = await billing.SaveSettingsAsync(
            new BillingSettingsRequest
            {
                OrganizationId = org,
                CommunityId = community,
                RatePerSqFt = 2.5m,
                BillingDay = 1,
                DueDays = 10,
                AutoGenerate = auto,
                LateFeeType = lateFeeType,
                LateFeeValue = lateFee,
                LateFeeGraceDays = grace,
                ReminderDaysBefore = 3,
                ReminderEveryDays = 7,
                PaymentInstructions = "UPI: society@okbank",
                SocietyName = "Sunrise Heights CHS",
            },
            manager,
            ct
        );
        Assert.True(r.Ok, r.Message);
    }

    private async Task<GenerateResultDto> Generate()
    {
        var r = await billing.GenerateAsync(new GenerateRequest { OrganizationId = org, CommunityId = community, Period = new DateOnly(2026, 12, 15) }, manager, ct);
        Assert.True(r.Ok, r.Message);
        return r.Value!;
    }

    private async Task<Bill> BillOf(Guid unit) => await db.Bills.Include(x => x.Lines).SingleAsync(x => x.UnitId == unit && x.Status != BillStatuses.Cancelled);

    private Task<Dwar.Resident.Api.Modules.Gate.Services.GateResult<BillDetailDto>> Pay(Guid bill, decimal amount, string method = "CASH", string? reference = null, DateOnly? on = null) =>
        billing.RecordPaymentAsync(
            bill,
            new PaymentRequest
            {
                OrganizationId = org,
                CommunityId = community,
                Amount = amount,
                PaidOn = on ?? new DateOnly(2026, 12, 2),
                Method = method,
                Reference = reference,
            },
            manager,
            ct
        );

    [Fact]
    public async Task Generating_NeedsARate_ThenBillsEveryFlatWithAnArea_Once()
    {
        var noRate = await billing.GenerateAsync(new GenerateRequest { OrganizationId = org, CommunityId = community, Period = December }, manager, ct);
        Assert.Equal("Set the rate per sq ft in billing settings first.", noRate.Message);

        await Configure();
        var preview = (await billing.PreviewAsync(org, community, December, ct)).Value!;
        Assert.Equal(3, preview.Flats);
        Assert.Equal(2, preview.ToBill);
        Assert.Equal(["C-303"], preview.MissingArea);
        Assert.Equal(3000m + 2126.25m, preview.TotalAmount);

        var result = await Generate();
        Assert.Equal(2, result.Created);
        var a101 = await BillOf(flatA101);
        Assert.Equal(3000m, a101.Total);
        Assert.Equal(December, a101.Period);
        Assert.Equal(new DateOnly(2026, 12, 12), a101.DueDate);
        Assert.StartsWith("MB-202612-000", a101.Number);
        Assert.Equal(2126.25m, (await BillOf(flatB202)).Total);

        // PDF stored and linked; residents told (in-app and email with the PDF).
        Assert.NotNull(a101.PdfFileId);
        var pdf = await db.StoredFiles.SingleAsync(x => x.Id == a101.PdfFileId);
        Assert.Equal(FilePurposes.BillingDocument, pdf.Purpose);
        await using (var stream = await storage.OpenReadAsync(pdf.StorageKey, ct))
        {
            var head = new byte[5];
            await stream!.ReadExactlyAsync(head, ct);
            Assert.Equal("%PDF-"u8.ToArray(), head);
        }
        Assert.Equal(1, await db.InternalNotifications.CountAsync(x => x.RecipientUserId == priya && x.EventCode == "BILL_ISSUED"));
        var email = await db.EmailMessages.SingleAsync();
        Assert.Equal("priya@example.com", email.ToAddress);
        Assert.Equal(a101.PdfFileId.ToString(), email.AttachmentFileIds);
        Assert.Contains("UPI: society@okbank", email.TextBody);

        Assert.Equal(0, (await Generate()).Created);
    }

    [Fact]
    public async Task Payments_UpdateTheBill_AndAreChecked()
    {
        await Configure();
        await Generate();
        var bill = await BillOf(flatA101);

        Assert.StartsWith("The amount is more than the balance due", (await Pay(bill.Id, 3000.01m)).Message);
        Assert.Equal("Enter the cheque number or transaction reference.", (await Pay(bill.Id, 100, "UPI")).Message);
        Assert.Equal("The payment date can't be in the future.", (await Pay(bill.Id, 100, on: new DateOnly(2026, 12, 3))).Message);

        var first = await Pay(bill.Id, 1000, "UPI", "UTR123");
        Assert.True(first.Ok, first.Message);
        Assert.Equal(BillStatuses.PartiallyPaid, first.Value!.Bill.Status);
        Assert.Equal(2000m, first.Value.Bill.Balance);
        Assert.Equal("RC-000001", first.Value.Payments.Single().ReceiptNumber);
        Assert.NotNull(first.Value.Payments.Single().ReceiptUrl);

        var second = await Pay(bill.Id, 2000);
        Assert.Equal(BillStatuses.Paid, second.Value!.Bill.Status);
        Assert.Equal(new DateOnly(2026, 12, 2), second.Value.Bill.PaidOn);
        Assert.Equal("This bill has nothing left to pay.", (await Pay(bill.Id, 1)).Message);
        Assert.Equal(2, await db.InternalNotifications.CountAsync(x => x.RecipientUserId == priya && x.EventCode == "BILL_PAYMENT"));
        Assert.Equal(2, await db.EmailMessages.CountAsync(x => x.Template == "billing.bill_payment" && x.AttachmentFileIds != null));
    }

    [Fact]
    public async Task VoidingAPayment_ReopensTheBill_AndOnlyUnpaidBillsCanBeCancelled()
    {
        await Configure();
        await Generate();
        var bill = await BillOf(flatA101);
        var paid = (await Pay(bill.Id, 3000)).Value!;
        var cancel = new BillingReasonRequest
        {
            OrganizationId = org,
            CommunityId = community,
            Reason = "Wrong area",
        };
        Assert.Equal("Cancel the payments of this bill first.", (await billing.CancelBillAsync(bill.Id, cancel, manager, ct)).Message);

        var voided = await billing.VoidPaymentAsync(
            paid.Payments.Single().Id,
            new BillingReasonRequest
            {
                OrganizationId = org,
                CommunityId = community,
                Reason = "Cheque bounced",
            },
            manager,
            ct
        );
        Assert.Equal(BillStatuses.Issued, voided.Value!.Bill.Status);
        Assert.Equal(3000m, voided.Value.Bill.Balance);
        Assert.True(voided.Value.Payments.Single().IsVoided);

        var cancelled = await billing.CancelBillAsync(bill.Id, cancel, manager, ct);
        Assert.Equal(BillStatuses.Cancelled, cancelled.Value!.Bill.Status);
        Assert.Equal(0m, cancelled.Value.Bill.Balance);
        // A cancelled month can be billed again.
        Assert.Equal(1, (await Generate()).Created);
    }

    [Fact]
    public async Task LateFee_IsAddedOnceAfterTheGracePeriod_AndCanBeWaived()
    {
        await Configure("PERCENT", 2, grace: 2);
        await Generate();
        await Pay((await BillOf(flatA101)).Id, 1000);

        clock.Now = clock.Now.AddDays(12); // 14 Dec: past due (12th), within grace
        Assert.Equal(0, (await billing.RunJobsAsync(ct)).LateFees);
        clock.Now = clock.Now.AddDays(1); // 15 Dec
        Assert.Equal(2, (await billing.RunJobsAsync(ct)).LateFees);
        Assert.Equal(0, (await billing.RunJobsAsync(ct)).LateFees);

        var a101 = await BillOf(flatA101);
        Assert.Equal(3040m, a101.Total); // 2% of the 2,000 still due
        Assert.True(a101.LateFeeApplied);
        Assert.Equal(1, await db.InternalNotifications.CountAsync(x => x.RecipientUserId == priya && x.EventCode == "BILL_LATE_FEE"));

        var waived = await billing.WaiveLateFeeAsync(a101.Id, new BillingScopeRequest { OrganizationId = org, CommunityId = community }, manager, ct);
        Assert.Equal(3000m, waived.Value!.Bill.Total);
        Assert.False(waived.Value.Bill.LateFeeApplied);
        Assert.Equal(0, (await billing.RunJobsAsync(ct)).LateFees);
    }

    [Fact]
    public async Task Reminders_BeforeTheDueDate_ThenEveryWeekWhileOverdue()
    {
        await Configure();
        await Generate();
        await Pay((await BillOf(flatB202)).Id, 2126.25m);

        Assert.Equal(0, (await billing.RunJobsAsync(ct)).Reminders); // 2 Dec, due 12 Dec
        clock.Now = clock.Now.AddDays(7); // 9 Dec: 3 days before
        Assert.Equal(1, (await billing.RunJobsAsync(ct)).Reminders);
        Assert.Equal(0, (await billing.RunJobsAsync(ct)).Reminders);
        clock.Now = clock.Now.AddDays(4); // 13 Dec: overdue
        Assert.Equal(1, (await billing.RunJobsAsync(ct)).Reminders);
        clock.Now = clock.Now.AddDays(3);
        Assert.Equal(0, (await billing.RunJobsAsync(ct)).Reminders);
        clock.Now = clock.Now.AddDays(4);
        Assert.Equal(1, (await billing.RunJobsAsync(ct)).Reminders);
        Assert.Equal(1, await db.InternalNotifications.CountAsync(x => x.RecipientUserId == priya && x.EventCode == "BILL_DUE_SOON"));
        Assert.Equal(2, await db.InternalNotifications.CountAsync(x => x.RecipientUserId == priya && x.EventCode == "BILL_OVERDUE"));
        Assert.Equal(0, await db.InternalNotifications.CountAsync(x => x.RecipientUserId == arjun && x.EventCode == "BILL_OVERDUE")); // paid
    }

    [Fact]
    public async Task AutoGenerate_RunsOncePerMonth_OnTheBillingDay()
    {
        await Configure(auto: true);
        Assert.Equal(2, (await billing.RunJobsAsync(ct)).Generated);
        Assert.Equal(0, (await billing.RunJobsAsync(ct)).Generated);
        Assert.Equal(new DateOnly(2026, 12, 1), (await BillOf(flatA101)).BillDate);
        clock.Now = new DateTimeOffset(2027, 1, 1, 6, 0, 0, TimeSpan.Zero);
        Assert.Equal(2, (await billing.RunJobsAsync(ct)).Generated);
    }

    [Fact]
    public async Task Residents_SeeOnlyTheirFlatsBills_AndStaffNeedPermission()
    {
        await Configure();
        await Generate();
        var mine = await billing.MyBillingAsync(priya, ct);
        var bill = Assert.Single(mine.Bills);
        Assert.Equal("A-101", bill.UnitLabel);
        Assert.Equal(3000m, mine.TotalDue);
        Assert.Equal("UPI: society@okbank", mine.PaymentInstructions);
        Assert.True((await billing.MyBillAsync(bill.Id, priya, ct)).Ok);
        Assert.False((await billing.MyBillAsync(bill.Id, arjun, ct)).Ok);

        clock.Now = clock.Now.AddDays(11);
        var summary = (await billing.SummaryAsync(org, community, December, ct)).Value!;
        Assert.Equal(2, summary.Bills);
        Assert.Equal(5126.25m, summary.OutstandingAll);
        Assert.Equal(2, summary.OverdueBills);
        var dues = (await billing.DuesAsync(org, community, ct)).Value!;
        Assert.Equal("A-101", dues.First().UnitLabel);
        var overdue = await billing.BillsAsync(org, community, new BillFilter { Status = "OVERDUE", Search = "B-2" }, ct);
        Assert.Equal("B-202", Assert.Single(overdue.Value!.Items).UnitLabel);

        canManage = false;
        Assert.True((await billing.BillsAsync(org, community, new BillFilter(), ct)).Ok); // view only
        Assert.False((await Pay(bill.Id, 10)).Ok);
    }

    [Fact]
    public async Task EmailWorker_AttachesTheStoredPdf()
    {
        await Configure();
        await Generate();
        var email = await db.EmailMessages.SingleAsync();
        MimeMessage? sent = null;
        var transport = Substitute.For<IEmailTransport>();
        transport.SendAsync(Arg.Do<MimeMessage>(m => sent = m), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        Assert.Equal(1, await EmailWorker.SendPendingAsync(db, transport, new EmailOptions(), clock, NullLogger.Instance, ct, storage));
        var attachment = Assert.Single(sent!.Attachments.OfType<MimePart>());
        Assert.EndsWith(".pdf", attachment.FileName);
        Assert.Equal("application/pdf", attachment.ContentType.MimeType);
        Assert.NotNull(email.SentAt);
    }
}
