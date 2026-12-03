using System.ComponentModel.DataAnnotations;

namespace Dwar.Resident.Api.Modules.Billing.Dtos;

public sealed record BillingSettingsDto(
    decimal RatePerSqFt,
    int BillingDay,
    int DueDays,
    bool AutoGenerate,
    string LateFeeType,
    decimal LateFeeValue,
    int LateFeeGraceDays,
    int ReminderDaysBefore,
    int ReminderEveryDays,
    string? PaymentInstructions,
    string? SocietyName,
    string? SocietyAddress,
    bool IsConfigured
);

public sealed record BillLineDto(string Kind, string Description, decimal Amount);

public sealed record BillDto(
    Guid Id,
    string Number,
    Guid OrganizationId,
    Guid CommunityId,
    Guid UnitId,
    string UnitLabel,
    DateOnly Period,
    DateOnly BillDate,
    DateOnly DueDate,
    decimal AreaSqFt,
    decimal RatePerSqFt,
    decimal Total,
    decimal AmountPaid,
    decimal Balance,
    string Status,
    bool Overdue,
    bool LateFeeApplied,
    DateOnly? PaidOn,
    string? PdfUrl
);

public sealed record PaymentDto(
    Guid Id,
    Guid BillId,
    string BillNumber,
    Guid UnitId,
    string UnitLabel,
    string ReceiptNumber,
    decimal Amount,
    DateOnly PaidOn,
    string Method,
    string? Reference,
    string? Note,
    bool IsVoided,
    string? VoidReason,
    string? ReceiptUrl
);

public sealed record BillDetailDto(
    BillDto Bill,
    IReadOnlyCollection<BillLineDto> Lines,
    IReadOnlyCollection<PaymentDto> Payments,
    string? CancelReason,
    string? PaymentInstructions
);

public sealed record BillingSummaryDto(
    DateOnly Period,
    int Bills,
    int PaidBills,
    decimal Billed,
    decimal CollectedThisPeriod,
    decimal OutstandingAll,
    int OverdueBills,
    decimal OverdueAmount
);

public sealed record GeneratePreviewDto(
    DateOnly Period,
    int Flats,
    int ToBill,
    int AlreadyBilled,
    IReadOnlyCollection<string> MissingArea,
    decimal TotalAmount,
    bool SettingsReady
);

public sealed record GenerateResultDto(DateOnly Period, int Created, int AlreadyBilled, IReadOnlyCollection<string> MissingArea, decimal TotalAmount);

public sealed record DuesRowDto(Guid UnitId, string UnitLabel, int UnpaidBills, decimal Balance, DateOnly OldestDue, bool Overdue);

/// <summary>Everything a resident sees on the maintenance screen.</summary>
public sealed record MyBillingDto(decimal TotalDue, decimal OverdueAmount, IReadOnlyCollection<BillDto> Bills, string? PaymentInstructions);

public abstract class BillingScopedRequest
{
    [Required]
    public Guid? OrganizationId { get; set; }

    [Required]
    public Guid? CommunityId { get; set; }
}

public sealed class BillingSettingsRequest : BillingScopedRequest
{
    [Range(0, 10_000)]
    public decimal RatePerSqFt { get; set; }

    [Range(1, 28)]
    public int BillingDay { get; set; } = 1;

    [Range(0, 90)]
    public int DueDays { get; set; } = 15;

    public bool AutoGenerate { get; set; }

    [Required, StringLength(10)]
    public string LateFeeType { get; set; } = "NONE";

    [Range(0, 100_000)]
    public decimal LateFeeValue { get; set; }

    [Range(0, 90)]
    public int LateFeeGraceDays { get; set; }

    [Range(0, 30)]
    public int ReminderDaysBefore { get; set; } = 3;

    [Range(0, 30)]
    public int ReminderEveryDays { get; set; } = 7;

    [StringLength(1000)]
    public string? PaymentInstructions { get; set; }

    /// <summary>Printed on bills and receipts.</summary>
    [StringLength(200)]
    public string? SocietyName { get; set; }

    [StringLength(300)]
    public string? SocietyAddress { get; set; }
}

public sealed class GenerateRequest : BillingScopedRequest
{
    /// <summary>Any day in the month to bill; the first day is used.</summary>
    [Required]
    public DateOnly? Period { get; set; }
}

public sealed class PaymentRequest : BillingScopedRequest
{
    [Range(0.01, 100_000_000)]
    public decimal Amount { get; set; }

    [Required]
    public DateOnly? PaidOn { get; set; }

    [Required, StringLength(20)]
    public string Method { get; set; } = "CASH";

    /// <summary>Cheque number, UPI / bank reference…</summary>
    [StringLength(100)]
    public string? Reference { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public sealed class BillingReasonRequest : BillingScopedRequest
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}

public sealed class BillingScopeRequest : BillingScopedRequest { }

public sealed class BillFilter
{
    public DateOnly? Period { get; set; }

    /// <summary>UNPAID, OVERDUE, PAID, CANCELLED, or empty for all.</summary>
    [StringLength(20)]
    public string? Status { get; set; }

    [StringLength(50)]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
