using System.Globalization;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Billing.Dtos;
using Dwar.Resident.Api.Modules.Billing.Entities;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Files.Entities;
using Dwar.Resident.Api.Modules.Files.Services;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Billing.Services;

/// <summary>
/// Monthly maintenance billing: area × rate per sq ft for every flat, payments recorded by the society office,
/// late fees and reminders. Residents are told at every step (in-app + push in their language, and an email with
/// the bill or receipt PDF).
/// Staff access is per community: BILLING_VIEW to see, BILLING_MANAGE to change anything.
/// </summary>
public sealed class BillingService(
    ResidentDbContext db,
    IExternalDirectory external,
    GateSupport support,
    IFileStorage storage,
    NotificationTexts texts,
    EmailOptions? emailOptions = null
)
{
    public const int MaxOverdueReminders = 6;
    private const string NoAccess = "Community not found or outside your scope.";
    private static readonly CultureInfo India = CultureInfo.GetCultureInfo("en-IN");
    private static readonly TimeZoneInfo Ist = FindZone("Asia/Kolkata");

    /// <summary>Today in India (bills and due dates are calendar dates).</summary>
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(support.Now, Ist).DateTime);

    // =====================================================================================
    // Settings
    // =====================================================================================

    public async Task<GateResult<BillingSettingsDto>> SettingsAsync(Guid o, Guid c, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: false, ct))
            return GateResult<BillingSettingsDto>.Fail(GateError.NotFound, NoAccess);
        return GateResult<BillingSettingsDto>.Success(Map(await SettingsFor(c, ct) ?? new BillingSettings(), configured: await SettingsFor(c, ct) is not null));
    }

    public async Task<GateResult<BillingSettingsDto>> SaveSettingsAsync(BillingSettingsRequest r, Guid actor, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await CanAsync(o, c, manage: true, ct))
            return GateResult<BillingSettingsDto>.Fail(GateError.NotFound, NoAccess);
        var lateFeeType = r.LateFeeType.Trim().ToUpperInvariant();
        if (!LateFeeTypes.All.Contains(lateFeeType))
            return GateResult<BillingSettingsDto>.Fail(GateError.Invalid, "Choose a valid late fee type.");
        if (lateFeeType == LateFeeTypes.Percent && r.LateFeeValue > 100)
            return GateResult<BillingSettingsDto>.Fail(GateError.Invalid, "A percentage late fee can be at most 100.");
        var s = await db.BillingSettings.SingleOrDefaultAsync(x => x.CommunityId == c, ct);
        if (s is null)
        {
            s = new BillingSettings
            {
                OrganizationId = o,
                CommunityId = c,
                CreatedBy = actor,
            };
            db.BillingSettings.Add(s);
        }
        else
        {
            s.UpdatedAt = support.Now;
            s.UpdatedBy = actor;
        }
        s.RatePerSqFt = Math.Round(r.RatePerSqFt, 2);
        s.BillingDay = r.BillingDay;
        s.DueDays = r.DueDays;
        s.AutoGenerate = r.AutoGenerate;
        s.LateFeeType = lateFeeType;
        s.LateFeeValue = lateFeeType == LateFeeTypes.None ? 0 : Math.Round(r.LateFeeValue, 2);
        s.LateFeeGraceDays = r.LateFeeGraceDays;
        s.ReminderDaysBefore = r.ReminderDaysBefore;
        s.ReminderEveryDays = r.ReminderEveryDays;
        s.PaymentInstructions = GateSupport.Clean(r.PaymentInstructions);
        s.SocietyName = GateSupport.Clean(r.SocietyName);
        s.SocietyAddress = GateSupport.Clean(r.SocietyAddress);
        support.Audit(o, c, null, actor, "billing.settings_updated", new { s.RatePerSqFt, s.DueDays, s.LateFeeType, s.LateFeeValue });
        await db.SaveChangesAsync(ct);
        return GateResult<BillingSettingsDto>.Success(Map(s, true), "Billing settings saved.");
    }

    // =====================================================================================
    // Generating bills
    // =====================================================================================

    public async Task<GateResult<GeneratePreviewDto>> PreviewAsync(Guid o, Guid c, DateOnly period, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: true, ct))
            return GateResult<GeneratePreviewDto>.Fail(GateError.NotFound, NoAccess);
        var s = await SettingsFor(c, ct);
        var month = FirstOfMonth(period);
        var plan = await PlanAsync(o, c, month, s?.RatePerSqFt ?? 0, ct);
        return GateResult<GeneratePreviewDto>.Success(
            new(month, plan.Flats, plan.ToBill.Count, plan.AlreadyBilled, plan.MissingArea, plan.ToBill.Sum(x => x.Amount), s is { RatePerSqFt: > 0 })
        );
    }

    public async Task<GateResult<GenerateResultDto>> GenerateAsync(GenerateRequest r, Guid actor, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        if (!await CanAsync(o, c, manage: true, ct))
            return GateResult<GenerateResultDto>.Fail(GateError.NotFound, NoAccess);
        var s = await SettingsFor(c, ct);
        if (s is null || s.RatePerSqFt <= 0)
            return GateResult<GenerateResultDto>.Fail(GateError.Invalid, "Set the rate per sq ft in billing settings first.");
        var month = FirstOfMonth(r.Period!.Value);
        if (month > FirstOfMonth(Today).AddMonths(1))
            return GateResult<GenerateResultDto>.Fail(GateError.Invalid, "Bills can be generated up to next month only.");
        var result = await GenerateCoreAsync(s, month, Today, actor, ct);
        return GateResult<GenerateResultDto>.Success(
            result,
            result.Created == 0 ? "No new bills: every flat with an area already has a bill for this month." : $"{result.Created} bills generated."
        );
    }

    private sealed record PlannedBill(Guid UnitId, string Label, decimal Area, decimal Amount);

    private sealed record Plan(int Flats, int AlreadyBilled, List<PlannedBill> ToBill, List<string> MissingArea);

    private async Task<Plan> PlanAsync(Guid o, Guid c, DateOnly month, decimal rate, CancellationToken ct)
    {
        var units = await db
            .Units.AsNoTracking()
            .Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive)
            .Select(x => new { x.Id, x.AreaSqFt })
            .ToListAsync(ct);
        var labels = await support.UnitLabelsAsync(units.Select(x => x.Id), ct);
        var billed = (
            await db.Bills.Where(x => x.CommunityId == c && x.Period == month && x.Status != BillStatuses.Cancelled).Select(x => x.UnitId).ToListAsync(ct)
        ).ToHashSet();
        var todo = units.Where(x => !billed.Contains(x.Id)).ToList();
        return new(
            units.Count,
            billed.Count,
            todo.Where(x => x.AreaSqFt > 0)
                .Select(x => new PlannedBill(x.Id, labels.GetValueOrDefault(x.Id, "?"), x.AreaSqFt!.Value, Round(x.AreaSqFt.Value * rate)))
                .OrderBy(x => x.Label)
                .ToList(),
            todo.Where(x => x.AreaSqFt is null or <= 0).Select(x => labels.GetValueOrDefault(x.Id, "?")).OrderBy(x => x).ToList()
        );
    }

    private async Task<GenerateResultDto> GenerateCoreAsync(BillingSettings s, DateOnly month, DateOnly billDate, Guid? actor, CancellationToken ct)
    {
        var plan = await PlanAsync(s.OrganizationId, s.CommunityId, month, s.RatePerSqFt, ct);
        var sequence = await db.Bills.CountAsync(x => x.CommunityId == s.CommunityId && x.Period == month, ct);
        var created = new List<(Bill Bill, string Label)>();
        foreach (var p in plan.ToBill)
        {
            var bill = new Bill
            {
                OrganizationId = s.OrganizationId,
                CommunityId = s.CommunityId,
                UnitId = p.UnitId,
                Number = $"MB-{month:yyyyMM}-{++sequence:0000}",
                Period = month,
                BillDate = billDate,
                DueDate = billDate.AddDays(s.DueDays),
                AreaSqFt = p.Area,
                RatePerSqFt = s.RatePerSqFt,
                Total = p.Amount,
                CreatedBy = actor,
                CreatedAt = support.Now,
            };
            bill.Lines.Add(
                new BillLine
                {
                    Bill = bill,
                    Kind = BillLineKinds.Maintenance,
                    Description = $"Maintenance for {BillingPdf.Month(month)}: {p.Area:0.##} sq ft x Rs. {s.RatePerSqFt:0.00}",
                    Amount = p.Amount,
                    CreatedBy = actor,
                }
            );
            db.Bills.Add(bill);
            created.Add((bill, p.Label));
        }
        if (created.Count > 0)
            support.Audit(
                s.OrganizationId,
                s.CommunityId,
                null,
                actor ?? Guid.Empty,
                "billing.bills_generated",
                new
                {
                    Period = month,
                    created.Count,
                    Total = created.Sum(x => x.Bill.Total),
                }
            );
        await db.SaveChangesAsync(ct);
        foreach (var (bill, label) in created)
        {
            bill.PdfFileId = await SavePdfAsync(BillingPdf.Bill(s, bill, label, []), $"{bill.Number}.pdf", bill.Id, actor, null, ct);
            await TellResidentsAsync(
                bill,
                label,
                "BILL_ISSUED",
                "Maintenance bill for {{month}} {{year}}",
                "₹{{amount}} for {{flat}}, due on {{due}}.",
                Args(bill, label, ("amount", Format(bill.Total))),
                actor,
                bill.PdfFileId,
                s.PaymentInstructions,
                ct
            );
        }
        await db.SaveChangesAsync(ct);
        return new(month, created.Count, plan.AlreadyBilled, plan.MissingArea, created.Sum(x => x.Bill.Total));
    }

    // =====================================================================================
    // Bills, payments and reports (staff)
    // =====================================================================================

    public async Task<GateResult<PagedResult<BillDto>>> BillsAsync(Guid o, Guid c, BillFilter f, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: false, ct))
            return GateResult<PagedResult<BillDto>>.Fail(GateError.NotFound, NoAccess);
        var today = Today;
        var q = db.Bills.AsNoTracking().Include(x => x.Lines).Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive);
        if (f.Period is { } period)
        {
            var month = FirstOfMonth(period);
            q = q.Where(x => x.Period == month);
        }
        q = GateSupport.Clean(f.Status)?.ToUpperInvariant() switch
        {
            "UNPAID" => q.Where(x => x.Status == BillStatuses.Issued || x.Status == BillStatuses.PartiallyPaid),
            "OVERDUE" => q.Where(x => (x.Status == BillStatuses.Issued || x.Status == BillStatuses.PartiallyPaid) && x.DueDate < today),
            "PAID" => q.Where(x => x.Status == BillStatuses.Paid),
            "CANCELLED" => q.Where(x => x.Status == BillStatuses.Cancelled),
            _ => q,
        };
        if (GateSupport.Clean(f.Search)?.ToUpperInvariant() is { } s)
        {
            var units = db.Units.Where(u => u.CommunityId == c && u.UnitNumber.ToUpper().Contains(s)).Select(u => u.Id);
            // Bill numbers match from the start ("MB-2026…"), so a flat search like "B-2" does not match every bill.
            q = q.Where(x => x.Number.ToUpper().StartsWith(s) || units.Contains(x.UnitId));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.Period).ThenBy(x => x.Number).Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToListAsync(ct);
        return GateResult<PagedResult<BillDto>>.Success(
            new()
            {
                Items = await MapAsync(rows, ct),
                TotalCount = total,
                Page = f.Page,
                PageSize = f.PageSize,
            }
        );
    }

    public async Task<GateResult<BillingSummaryDto>> SummaryAsync(Guid o, Guid c, DateOnly period, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: false, ct))
            return GateResult<BillingSummaryDto>.Fail(GateError.NotFound, NoAccess);
        var month = FirstOfMonth(period);
        var next = month.AddMonths(1);
        var today = Today;
        var all = db.Bills.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive);
        var thisMonth = await all.Where(x => x.Period == month && x.Status != BillStatuses.Cancelled)
            .Select(x => new { x.Total, x.Status })
            .ToListAsync(ct);
        var unpaid = await all.Where(x => x.Status == BillStatuses.Issued || x.Status == BillStatuses.PartiallyPaid)
            .Select(x => new { Balance = x.Total - x.AmountPaid, x.DueDate })
            .ToListAsync(ct);
        var collected = await db
            .BillPayments.Where(x => x.OrganizationId == o && x.CommunityId == c && !x.IsVoided && x.PaidOn >= month && x.PaidOn < next)
            .SumAsync(x => (decimal?)x.Amount, ct);
        var overdue = unpaid.Where(x => x.DueDate < today).ToList();
        return GateResult<BillingSummaryDto>.Success(
            new(
                month,
                thisMonth.Count,
                thisMonth.Count(x => x.Status == BillStatuses.Paid),
                thisMonth.Sum(x => x.Total),
                collected ?? 0,
                unpaid.Sum(x => Math.Max(0, x.Balance)),
                overdue.Count,
                overdue.Sum(x => Math.Max(0, x.Balance))
            )
        );
    }

    public async Task<GateResult<IReadOnlyCollection<DuesRowDto>>> DuesAsync(Guid o, Guid c, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: false, ct))
            return GateResult<IReadOnlyCollection<DuesRowDto>>.Fail(GateError.NotFound, NoAccess);
        var today = Today;
        var rows = await db
            .Bills.AsNoTracking()
            .Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive && (x.Status == BillStatuses.Issued || x.Status == BillStatuses.PartiallyPaid))
            .Select(x => new
            {
                x.UnitId,
                Balance = x.Total - x.AmountPaid,
                x.DueDate,
            })
            .ToListAsync(ct);
        var labels = await support.UnitLabelsAsync(rows.Select(x => x.UnitId), ct);
        return GateResult<IReadOnlyCollection<DuesRowDto>>.Success(
            rows.GroupBy(x => x.UnitId)
                .Select(g => new DuesRowDto(
                    g.Key,
                    labels.GetValueOrDefault(g.Key, "?"),
                    g.Count(),
                    g.Sum(x => Math.Max(0, x.Balance)),
                    g.Min(x => x.DueDate),
                    g.Min(x => x.DueDate) < today
                ))
                .OrderByDescending(x => x.Balance)
                .ToArray()
        );
    }

    public async Task<GateResult<PagedResult<PaymentDto>>> PaymentsAsync(Guid o, Guid c, DateOnly? period, int page, int pageSize, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: false, ct))
            return GateResult<PagedResult<PaymentDto>>.Fail(GateError.NotFound, NoAccess);
        var q = db.BillPayments.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive);
        if (period is { } p)
        {
            var month = FirstOfMonth(p);
            var next = month.AddMonths(1);
            q = q.Where(x => x.PaidOn >= month && x.PaidOn < next);
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.PaidOn).ThenByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return GateResult<PagedResult<PaymentDto>>.Success(
            new()
            {
                Items = await MapPaymentsAsync(rows, ct),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
            }
        );
    }

    public async Task<GateResult<BillDetailDto>> BillAsync(Guid id, Guid o, Guid c, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: false, ct))
            return GateResult<BillDetailDto>.Fail(GateError.NotFound, NoAccess);
        var bill = await LoadBillAsync(id, o, c, track: false, ct);
        return bill is null ? GateResult<BillDetailDto>.Fail(GateError.NotFound, "Bill not found.") : GateResult<BillDetailDto>.Success(await DetailAsync(bill, ct));
    }

    public async Task<GateResult<BillDetailDto>> RecordPaymentAsync(Guid billId, PaymentRequest r, Guid actor, CancellationToken ct)
    {
        var (bill, error) = await ManagedBillAsync(billId, r.OrganizationId!.Value, r.CommunityId!.Value, ct);
        if (error is not null)
            return error;
        var method = r.Method.Trim().ToUpperInvariant();
        if (!PaymentMethods.All.Contains(method))
            return GateResult<BillDetailDto>.Fail(GateError.Invalid, "Choose a valid payment method.");
        if (!BillStatuses.Unpaid.Contains(bill!.Status))
            return GateResult<BillDetailDto>.Fail(GateError.Conflict, "This bill has nothing left to pay.");
        var amount = Math.Round(r.Amount, 2);
        if (amount > bill.Balance)
            return GateResult<BillDetailDto>.Fail(GateError.Invalid, $"The amount is more than the balance due ({Format(bill.Balance)}).");
        if (r.PaidOn!.Value > Today)
            return GateResult<BillDetailDto>.Fail(GateError.Invalid, "The payment date can't be in the future.");
        if (method is "CHEQUE" or "UPI" or "BANK_TRANSFER" && GateSupport.Clean(r.Reference) is null)
            return GateResult<BillDetailDto>.Fail(GateError.Invalid, "Enter the cheque number or transaction reference.");
        var receipts = await db.BillPayments.CountAsync(x => x.CommunityId == bill.CommunityId, ct);
        var payment = new BillPayment
        {
            OrganizationId = bill.OrganizationId,
            CommunityId = bill.CommunityId,
            UnitId = bill.UnitId,
            BillId = bill.Id,
            ReceiptNumber = $"RC-{receipts + 1:000000}",
            Amount = amount,
            PaidOn = r.PaidOn.Value,
            Method = method,
            Reference = GateSupport.Clean(r.Reference),
            Note = GateSupport.Clean(r.Note),
            CreatedBy = actor,
            CreatedAt = support.Now,
        };
        db.BillPayments.Add(payment);
        bill.AmountPaid += amount;
        Recalculate(bill, payment.PaidOn);
        Touch(bill, actor);
        support.Audit(bill.OrganizationId, bill.CommunityId, bill.UnitId, actor, "billing.payment_recorded", new { bill.Number, payment.ReceiptNumber, amount, method });
        await SaveAsync(ct);

        var settings = await SettingsFor(bill.CommunityId, ct) ?? new BillingSettings();
        var label = await LabelAsync(bill.UnitId, ct);
        payment.ReceiptFileId = await SavePdfAsync(BillingPdf.Receipt(settings, bill, payment, label), $"{payment.ReceiptNumber}.pdf", payment.Id, actor, null, ct);
        await RefreshBillPdfAsync(bill, settings, label, actor, ct);
        await TellResidentsAsync(
            bill,
            label,
            "BILL_PAYMENT",
            "Payment received",
            "₹{{amount}} received for {{flat}}. Receipt {{receipt}}.",
            Args(bill, label, ("amount", Format(amount)), ("receipt", payment.ReceiptNumber)),
            actor,
            payment.ReceiptFileId,
            null,
            ct
        );
        await db.SaveChangesAsync(ct);
        return GateResult<BillDetailDto>.Success(await DetailAsync(bill, ct), $"Payment recorded. Receipt {payment.ReceiptNumber}.");
    }

    public async Task<GateResult<BillDetailDto>> VoidPaymentAsync(Guid paymentId, BillingReasonRequest r, Guid actor, CancellationToken ct)
    {
        var payment = await db.BillPayments.SingleOrDefaultAsync(
            x => x.Id == paymentId && x.OrganizationId == r.OrganizationId && x.CommunityId == r.CommunityId,
            ct
        );
        if (payment is null)
            return GateResult<BillDetailDto>.Fail(GateError.NotFound, "Payment not found.");
        var (bill, error) = await ManagedBillAsync(payment.BillId, payment.OrganizationId, payment.CommunityId, ct);
        if (error is not null)
            return error;
        if (payment.IsVoided)
            return GateResult<BillDetailDto>.Fail(GateError.Conflict, "This payment is already cancelled.");
        payment.IsVoided = true;
        payment.VoidReason = r.Reason.Trim();
        payment.VoidedAt = support.Now;
        payment.UpdatedAt = support.Now;
        payment.UpdatedBy = actor;
        bill!.AmountPaid = Math.Max(0, bill.AmountPaid - payment.Amount);
        Recalculate(bill, null);
        Touch(bill, actor);
        support.Audit(bill.OrganizationId, bill.CommunityId, bill.UnitId, actor, "billing.payment_voided", new { payment.ReceiptNumber, payment.Amount, payment.VoidReason });
        await SaveAsync(ct);
        var settings = await SettingsFor(bill.CommunityId, ct) ?? new BillingSettings();
        var label = await LabelAsync(bill.UnitId, ct);
        payment.ReceiptFileId = await SavePdfAsync(
            BillingPdf.Receipt(settings, bill, payment, label),
            $"{payment.ReceiptNumber}.pdf",
            payment.Id,
            actor,
            payment.ReceiptFileId,
            ct
        );
        await RefreshBillPdfAsync(bill, settings, label, actor, ct);
        await TellResidentsAsync(
            bill,
            label,
            "BILL_PAYMENT_VOIDED",
            "Payment cancelled",
            "A payment of ₹{{amount}} for {{flat}} was cancelled by the society office. Receipt {{receipt}}.",
            Args(bill, label, ("amount", Format(payment.Amount)), ("receipt", payment.ReceiptNumber)),
            actor,
            null,
            null,
            ct
        );
        await db.SaveChangesAsync(ct);
        return GateResult<BillDetailDto>.Success(await DetailAsync(bill, ct), "Payment cancelled.");
    }

    public async Task<GateResult<BillDetailDto>> CancelBillAsync(Guid billId, BillingReasonRequest r, Guid actor, CancellationToken ct)
    {
        var (bill, error) = await ManagedBillAsync(billId, r.OrganizationId!.Value, r.CommunityId!.Value, ct);
        if (error is not null)
            return error;
        if (bill!.Status == BillStatuses.Cancelled)
            return GateResult<BillDetailDto>.Fail(GateError.Conflict, "This bill is already cancelled.");
        if (bill.AmountPaid > 0)
            return GateResult<BillDetailDto>.Fail(GateError.Conflict, "Cancel the payments of this bill first.");
        bill.Status = BillStatuses.Cancelled;
        bill.CancelReason = r.Reason.Trim();
        Touch(bill, actor);
        support.Audit(bill.OrganizationId, bill.CommunityId, bill.UnitId, actor, "billing.bill_cancelled", new { bill.Number, bill.CancelReason });
        await SaveAsync(ct);
        var label = await LabelAsync(bill.UnitId, ct);
        await RefreshBillPdfAsync(bill, await SettingsFor(bill.CommunityId, ct) ?? new BillingSettings(), label, actor, ct);
        await TellResidentsAsync(
            bill,
            label,
            "BILL_CANCELLED",
            "Maintenance bill cancelled",
            "Bill {{number}} for {{flat}} was cancelled.",
            Args(bill, label),
            actor,
            null,
            null,
            ct
        );
        await db.SaveChangesAsync(ct);
        return GateResult<BillDetailDto>.Success(await DetailAsync(bill, ct), "Bill cancelled.");
    }

    public async Task<GateResult<BillDetailDto>> WaiveLateFeeAsync(Guid billId, BillingScopeRequest r, Guid actor, CancellationToken ct)
    {
        var (bill, error) = await ManagedBillAsync(billId, r.OrganizationId!.Value, r.CommunityId!.Value, ct);
        if (error is not null)
            return error;
        var fees = bill!.Lines.Where(x => x.Kind == BillLineKinds.LateFee && x.IsActive).ToList();
        if (fees.Count == 0 || bill.Status == BillStatuses.Cancelled)
            return GateResult<BillDetailDto>.Fail(GateError.Conflict, "This bill has no late fee.");
        foreach (var fee in fees)
        {
            fee.IsActive = false;
            fee.UpdatedAt = support.Now;
            fee.UpdatedBy = actor;
        }
        // Stays marked as applied, so the fee is not added again.
        Recalculate(bill, bill.PaidOn ?? Today);
        Touch(bill, actor);
        support.Audit(bill.OrganizationId, bill.CommunityId, bill.UnitId, actor, "billing.late_fee_waived", new { bill.Number, Amount = fees.Sum(x => x.Amount) });
        await SaveAsync(ct);
        await RefreshBillPdfAsync(bill, await SettingsFor(bill.CommunityId, ct) ?? new BillingSettings(), await LabelAsync(bill.UnitId, ct), actor, ct);
        await db.SaveChangesAsync(ct);
        return GateResult<BillDetailDto>.Success(await DetailAsync(bill, ct), "Late fee waived.");
    }

    // =====================================================================================
    // Residents
    // =====================================================================================

    public async Task<MyBillingDto> MyBillingAsync(Guid user, CancellationToken ct)
    {
        var units = await support.MyUnitsAsync(user, ct);
        var ids = units.Select(x => x.UnitId).ToArray();
        var bills = await db
            .Bills.AsNoTracking()
            .Include(x => x.Lines)
            .Where(x => ids.Contains(x.UnitId) && x.IsActive && x.Status != BillStatuses.Cancelled)
            .OrderByDescending(x => x.Period)
            .ThenBy(x => x.Number)
            .Take(36)
            .ToListAsync(ct);
        var mapped = await MapAsync(bills, ct);
        var communities = units.Select(x => x.CommunityId).Distinct().ToArray();
        var instructions = await db
            .BillingSettings.AsNoTracking()
            .Where(x => communities.Contains(x.CommunityId) && x.PaymentInstructions != null)
            .Select(x => x.PaymentInstructions)
            .FirstOrDefaultAsync(ct);
        return new(mapped.Sum(x => x.Balance), mapped.Where(x => x.Overdue).Sum(x => x.Balance), mapped, instructions);
    }

    public async Task<GateResult<BillDetailDto>> MyBillAsync(Guid id, Guid user, CancellationToken ct)
    {
        var units = (await support.MyUnitsAsync(user, ct)).Select(x => x.UnitId).ToArray();
        var bill = await db.Bills.AsNoTracking().Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id && units.Contains(x.UnitId) && x.IsActive, ct);
        return bill is null ? GateResult<BillDetailDto>.Fail(GateError.NotFound, "Bill not found.") : GateResult<BillDetailDto>.Success(await DetailAsync(bill, ct));
    }

    // =====================================================================================
    // Background jobs: automatic bills, late fees, reminders
    // =====================================================================================

    public async Task<(int Generated, int LateFees, int Reminders)> RunJobsAsync(CancellationToken ct)
    {
        var today = Today;
        var generated = 0;
        foreach (var s in await db.BillingSettings.Where(x => x.IsActive && x.AutoGenerate && x.RatePerSqFt > 0).ToListAsync(ct))
        {
            var month = FirstOfMonth(today);
            if (today.Day < s.BillingDay || s.LastAutoGeneratedMonth == month)
                continue;
            generated += (await GenerateCoreAsync(s, month, new DateOnly(month.Year, month.Month, s.BillingDay), null, ct)).Created;
            s.LastAutoGeneratedMonth = month;
            await db.SaveChangesAsync(ct);
        }
        return (generated, await ApplyLateFeesAsync(today, ct), await SendRemindersAsync(today, ct));
    }

    private async Task<int> ApplyLateFeesAsync(DateOnly today, CancellationToken ct)
    {
        var settings = await db.BillingSettings.AsNoTracking().Where(x => x.IsActive && x.LateFeeType != LateFeeTypes.None).ToListAsync(ct);
        var count = 0;
        foreach (var s in settings)
        {
            var candidates = await db
                .Bills.Include(x => x.Lines)
                .Where(x =>
                    x.CommunityId == s.CommunityId
                    && x.IsActive
                    && !x.LateFeeApplied
                    && (x.Status == BillStatuses.Issued || x.Status == BillStatuses.PartiallyPaid)
                    && x.DueDate < today
                )
                .Take(200)
                .ToListAsync(ct);
            foreach (var bill in candidates.Where(x => x.DueDate.AddDays(s.LateFeeGraceDays) < today))
            {
                var fee = s.LateFeeType == LateFeeTypes.Fixed ? s.LateFeeValue : Round(bill.Balance * s.LateFeeValue / 100m);
                bill.LateFeeApplied = true;
                Touch(bill, null);
                if (fee <= 0)
                    continue;
                bill.Lines.Add(
                    new BillLine
                    {
                        Bill = bill,
                        Kind = BillLineKinds.LateFee,
                        Description = $"Late fee (not paid by {BillingPdf.Date(bill.DueDate)})",
                        Amount = fee,
                    }
                );
                db.BillLines.Add(bill.Lines.Last());
                Recalculate(bill, null);
                await db.SaveChangesAsync(ct);
                var label = await LabelAsync(bill.UnitId, ct);
                await RefreshBillPdfAsync(bill, s, label, null, ct);
                await TellResidentsAsync(
                    bill,
                    label,
                    "BILL_LATE_FEE",
                    "Late fee added",
                    "A late fee of ₹{{fee}} was added to bill {{number}} for {{flat}}. Now due: ₹{{amount}}.",
                    Args(bill, label, ("fee", Format(fee)), ("amount", Format(bill.Balance))),
                    null,
                    bill.PdfFileId,
                    s.PaymentInstructions,
                    ct
                );
                count++;
            }
            await db.SaveChangesAsync(ct);
        }
        return count;
    }

    private async Task<int> SendRemindersAsync(DateOnly today, CancellationToken ct)
    {
        var settings = await db.BillingSettings.AsNoTracking().Where(x => x.IsActive).ToDictionaryAsync(x => x.CommunityId, ct);
        var now = support.Now;
        var bills = await db
            .Bills.Where(x => x.IsActive && (x.Status == BillStatuses.Issued || x.Status == BillStatuses.PartiallyPaid))
            .Take(1000)
            .ToListAsync(ct);
        var count = 0;
        foreach (var bill in bills)
        {
            if (!settings.TryGetValue(bill.CommunityId, out var s))
                continue;
            var dueSoon =
                s.ReminderDaysBefore > 0 && bill.DueSoonReminderAt is null && today >= bill.DueDate.AddDays(-s.ReminderDaysBefore) && today <= bill.DueDate;
            var overdue =
                s.ReminderEveryDays > 0
                && today > bill.DueDate
                && bill.OverdueReminders < MaxOverdueReminders
                && (bill.LastOverdueReminderAt is null || now - bill.LastOverdueReminderAt >= TimeSpan.FromDays(s.ReminderEveryDays));
            if (!dueSoon && !overdue)
                continue;
            var label = await LabelAsync(bill.UnitId, ct);
            if (dueSoon)
            {
                bill.DueSoonReminderAt = now;
                await TellResidentsAsync(
                    bill,
                    label,
                    "BILL_DUE_SOON",
                    "Maintenance due soon",
                    "₹{{amount}} for {{flat}} is due on {{due}}.",
                    Args(bill, label, ("amount", Format(bill.Balance))),
                    null,
                    bill.PdfFileId,
                    s.PaymentInstructions,
                    ct
                );
            }
            else
            {
                bill.LastOverdueReminderAt = now;
                bill.OverdueReminders++;
                await TellResidentsAsync(
                    bill,
                    label,
                    "BILL_OVERDUE",
                    "Maintenance overdue",
                    "₹{{amount}} for {{flat}} was due on {{due}}. Please pay as soon as possible.",
                    Args(bill, label, ("amount", Format(bill.Balance))),
                    null,
                    bill.PdfFileId,
                    s.PaymentInstructions,
                    ct
                );
            }
            count++;
        }
        await db.SaveChangesAsync(ct);
        return count;
    }

    // =====================================================================================
    // Helpers
    // =====================================================================================

    private async Task<bool> CanAsync(Guid o, Guid c, bool manage, CancellationToken ct)
    {
        var allowed =
            await external.CommunityPermissionAsync(c, PermissionCodes.BillingManage, ct)
            || !manage && await external.CommunityPermissionAsync(c, PermissionCodes.BillingView, ct);
        return allowed
            && (
                await db.Units.AnyAsync(x => x.CommunityId == c && x.OrganizationId == o, ct)
                || await db.BillingSettings.AnyAsync(x => x.CommunityId == c && x.OrganizationId == o, ct)
            );
    }

    private Task<BillingSettings?> SettingsFor(Guid c, CancellationToken ct) => db.BillingSettings.SingleOrDefaultAsync(x => x.CommunityId == c && x.IsActive, ct);

    private Task<Bill?> LoadBillAsync(Guid id, Guid o, Guid c, bool track, CancellationToken ct) =>
        (track ? db.Bills : db.Bills.AsNoTracking()).Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == o && x.CommunityId == c && x.IsActive, ct);

    private async Task<(Bill? Bill, GateResult<BillDetailDto>? Error)> ManagedBillAsync(Guid id, Guid o, Guid c, CancellationToken ct)
    {
        if (!await CanAsync(o, c, manage: true, ct))
            return (null, GateResult<BillDetailDto>.Fail(GateError.NotFound, NoAccess));
        var bill = await LoadBillAsync(id, o, c, track: true, ct);
        return bill is null ? (null, GateResult<BillDetailDto>.Fail(GateError.NotFound, "Bill not found.")) : (bill, null);
    }

    /// <summary>Total from the active lines; status from what is paid.</summary>
    private static void Recalculate(Bill b, DateOnly? paidOn)
    {
        b.Total = b.Lines.Where(x => x.IsActive).Sum(x => x.Amount);
        if (b.Status == BillStatuses.Cancelled)
            return;
        b.Status =
            b.AmountPaid <= 0 ? BillStatuses.Issued
            : b.AmountPaid >= b.Total ? BillStatuses.Paid
            : BillStatuses.PartiallyPaid;
        b.PaidOn = b.Status == BillStatuses.Paid ? b.PaidOn ?? paidOn : null;
    }

    private void Touch(Bill b, Guid? actor)
    {
        b.UpdatedAt = support.Now;
        b.UpdatedBy = actor;
        b.Version = Guid.NewGuid();
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("The bill was changed by someone else. Reload and try again.");
        }
    }

    private async Task<string> LabelAsync(Guid unitId, CancellationToken ct) => (await support.UnitLabelsAsync([unitId], ct)).GetValueOrDefault(unitId, "?");

    private async Task RefreshBillPdfAsync(Bill bill, BillingSettings settings, string label, Guid? actor, CancellationToken ct)
    {
        var payments = await db.BillPayments.AsNoTracking().Where(x => x.BillId == bill.Id).ToListAsync(ct);
        bill.PdfFileId = await SavePdfAsync(BillingPdf.Bill(settings, bill, label, payments), $"{bill.Number}.pdf", bill.Id, actor, bill.PdfFileId, ct);
    }

    /// <summary>Stores a generated PDF; the one it replaces is retired (and deleted by the file clean-up a week later).</summary>
    private async Task<Guid> SavePdfAsync(byte[] pdf, string name, Guid owner, Guid? actor, Guid? replaces, CancellationToken ct)
    {
        var now = support.Now;
        var file = new StoredFile
        {
            Purpose = FilePurposes.BillingDocument,
            OwnerId = owner,
            AttachedAt = now,
            FileName = name,
            ContentType = "application/pdf",
            SizeBytes = pdf.Length,
            CreatedBy = actor,
            CreatedAt = now,
        };
        file.StorageKey = $"billing-document/{now:yyyy}/{now:MM}/{file.Id:N}.pdf";
        using (var stream = new MemoryStream(pdf))
            await storage.SaveAsync(file.StorageKey, stream, file.ContentType, ct);
        db.StoredFiles.Add(file);
        if (replaces is { } old && await db.StoredFiles.FindAsync([old], ct) is { } previous)
        {
            previous.IsActive = false;
            previous.UpdatedAt = now;
        }
        return file.Id;
    }

    private static Dictionary<string, string> Args(Bill bill, string flat, params (string Key, string Value)[] more)
    {
        var args = new Dictionary<string, string>
        {
            ["flat"] = flat,
            ["number"] = bill.Number,
            ["month"] = bill.Period.ToString("MMMM", CultureInfo.InvariantCulture),
            ["year"] = bill.Period.Year.ToString(CultureInfo.InvariantCulture),
            ["due"] = bill.DueDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        };
        foreach (var (k, v) in more)
            args[k] = v;
        return args;
    }

    /// <summary>
    /// In-app + push to everyone living in the flat, and an email (with the PDF attached) to every approved resident
    /// of the flat who has an email address, each in their app language.
    /// </summary>
    private async Task TellResidentsAsync(
        Bill bill,
        string flat,
        string eventCode,
        string titleKey,
        string messageKey,
        Dictionary<string, string> args,
        Guid? actor,
        Guid? attachment,
        string? paymentInstructions,
        CancellationToken ct
    )
    {
        foreach (var user in (await support.UnitResidentUserIdsAsync(bill.UnitId, ct)).Where(x => x != actor))
            db.InternalNotifications.Add(
                Notifications.Services.Notifications.Build(
                    bill.OrganizationId,
                    bill.CommunityId,
                    user,
                    eventCode,
                    titleKey,
                    messageKey,
                    args,
                    "Bill",
                    bill.Id,
                    actor
                )
            );
        if (emailOptions is null)
            return;
        var people = await (
            from a in db.ResidentUnitAssignments.AsNoTracking()
            join s in db.ResidentCommunityScopes.AsNoTracking() on a.ResidentScopeId equals s.Id
            join r in db.Residents.AsNoTracking() on a.ResidentId equals r.Id
            where a.UnitId == bill.UnitId && a.IsActive && s.IsActive && s.ApprovalStatusCode == "APPROVED" && r.IsActive && r.Email != null
            select new
            {
                r.UserId,
                r.FirstName,
                r.LastName,
                Email = r.Email!,
            }
        ).ToListAsync(ct);
        foreach (var person in people.DistinctBy(x => x.Email))
        {
            var language = person.UserId is { } u
                ? await db.DeviceTokens.Where(x => x.UserId == u && x.IsActive).OrderByDescending(x => x.LastSeenAt).Select(x => x.Language).FirstOrDefaultAsync(ct)
                : null;
            var lang = NotificationTexts.NormalizeLanguage(language);
            var personal = new Dictionary<string, string>(args) { ["name"] = person.FirstName };
            string T(string key) => texts.Render(key, personal, lang);
            var paragraphs = new List<string> { T("Hello {{name}},"), T(messageKey) };
            if (paymentInstructions is not null)
                paragraphs.Add(T("How to pay:") + " " + paymentInstructions);
            if (attachment is not null)
                paragraphs.Add(T("The document is attached to this email as a PDF."));
            var email = EmailComposer.Compose(
                person.Email,
                $"{person.FirstName} {person.LastName}",
                "billing." + eventCode.ToLowerInvariant(),
                $"Dwar · {T(titleKey)} · {flat}",
                T(titleKey),
                paragraphs,
                T("Open Dwar"),
                emailOptions.AppUrl,
                T("You received this email because you live in {{flat}}.")
            );
            email.AttachmentFileIds = attachment?.ToString();
            email.CreatedBy = actor;
            db.EmailMessages.Add(email);
        }
    }

    private async Task<BillDetailDto> DetailAsync(Bill bill, CancellationToken ct)
    {
        var payments = await db.BillPayments.AsNoTracking().Where(x => x.BillId == bill.Id).OrderBy(x => x.PaidOn).ThenBy(x => x.CreatedAt).ToListAsync(ct);
        var settings = await db.BillingSettings.AsNoTracking().FirstOrDefaultAsync(x => x.CommunityId == bill.CommunityId, ct);
        return new(
            (await MapAsync([bill], ct))[0],
            bill.Lines.Where(x => x.IsActive).OrderBy(x => x.CreatedAt).Select(x => new BillLineDto(x.Kind, x.Description, x.Amount)).ToArray(),
            await MapPaymentsAsync(payments, ct),
            bill.CancelReason,
            settings?.PaymentInstructions
        );
    }

    private async Task<List<BillDto>> MapAsync(IReadOnlyCollection<Bill> bills, CancellationToken ct)
    {
        var labels = await support.UnitLabelsAsync(bills.Select(x => x.UnitId), ct);
        var today = Today;
        return bills
            .Select(b => new BillDto(
                b.Id,
                b.Number,
                b.OrganizationId,
                b.CommunityId,
                b.UnitId,
                labels.GetValueOrDefault(b.UnitId, "?"),
                b.Period,
                b.BillDate,
                b.DueDate,
                b.AreaSqFt,
                b.RatePerSqFt,
                b.Total,
                b.AmountPaid,
                b.Balance,
                b.Status,
                BillStatuses.Unpaid.Contains(b.Status) && b.DueDate < today,
                b.LateFeeApplied && b.Lines.Any(x => x.Kind == BillLineKinds.LateFee && x.IsActive),
                b.PaidOn,
                support.Links.Url(b.PdfFileId)
            ))
            .ToList();
    }

    private async Task<List<PaymentDto>> MapPaymentsAsync(IReadOnlyCollection<BillPayment> payments, CancellationToken ct)
    {
        var labels = await support.UnitLabelsAsync(payments.Select(x => x.UnitId), ct);
        var billIds = payments.Select(x => x.BillId).Distinct().ToArray();
        var numbers = await db.Bills.AsNoTracking().Where(x => billIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Number, ct);
        return payments
            .Select(p => new PaymentDto(
                p.Id,
                p.BillId,
                numbers.GetValueOrDefault(p.BillId, "?"),
                p.UnitId,
                labels.GetValueOrDefault(p.UnitId, "?"),
                p.ReceiptNumber,
                p.Amount,
                p.PaidOn,
                p.Method,
                p.Reference,
                p.Note,
                p.IsVoided,
                p.VoidReason,
                support.Links.Url(p.ReceiptFileId)
            ))
            .ToList();
    }

    private static BillingSettingsDto Map(BillingSettings s, bool configured) =>
        new(
            s.RatePerSqFt,
            s.BillingDay,
            s.DueDays,
            s.AutoGenerate,
            s.LateFeeType,
            s.LateFeeValue,
            s.LateFeeGraceDays,
            s.ReminderDaysBefore,
            s.ReminderEveryDays,
            s.PaymentInstructions,
            s.SocietyName,
            s.SocietyAddress,
            configured
        );

    public static DateOnly FirstOfMonth(DateOnly d) => new(d.Year, d.Month, 1);

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Format(decimal amount) => amount.ToString("N2", India);

    private static TimeZoneInfo FindZone(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
