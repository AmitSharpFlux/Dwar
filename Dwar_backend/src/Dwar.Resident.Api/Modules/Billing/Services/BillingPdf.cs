using System.Globalization;
using Dwar.Resident.Api.Modules.Billing.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Dwar.Resident.Api.Modules.Billing.Services;

/// <summary>
/// Bill and receipt PDFs (A4, English). QuestPDF is used under its Community licence, which is free for
/// organisations with less than USD 1M annual revenue; larger organisations need a paid licence.
/// Amounts are printed as "Rs." because the standard PDF fonts have no ₹ sign.
/// </summary>
public static class BillingPdf
{
    private static readonly CultureInfo India = CultureInfo.GetCultureInfo("en-IN");

    static BillingPdf() => QuestPDF.Settings.License = LicenseType.Community;

    public static string Money(decimal amount) => "Rs. " + amount.ToString("N2", India);

    public static string Date(DateOnly date) => date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    public static string Month(DateOnly period) => period.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    public static byte[] Bill(BillingSettings settings, Bill bill, string unitLabel, IReadOnlyCollection<BillPayment> payments) =>
        Document
            .Create(doc =>
                doc.Page(page =>
                {
                    Setup(page);
                    page.Header().Element(h => Header(h, settings, "MAINTENANCE BILL", bill.Number));
                    page.Content()
                        .PaddingVertical(16)
                        .Column(col =>
                        {
                            col.Spacing(14);
                            col.Item()
                                .Row(row =>
                                {
                                    row.RelativeItem().Element(c => Facts(c, ("Flat", unitLabel), ("Billing month", Month(bill.Period))));
                                    row.RelativeItem()
                                        .Element(c => Facts(c, ("Bill date", Date(bill.BillDate)), ("Due date", Date(bill.DueDate)), ("Status", StatusText(bill))));
                                });
                            col.Item()
                                .Table(t =>
                                {
                                    t.ColumnsDefinition(c =>
                                    {
                                        c.RelativeColumn(4);
                                        c.RelativeColumn(1.4f);
                                    });
                                    t.Header(h =>
                                    {
                                        h.Cell().Element(HeaderCell).Text("Description");
                                        h.Cell().Element(HeaderCell).AlignRight().Text("Amount");
                                    });
                                    foreach (var line in bill.Lines.Where(x => x.IsActive).OrderBy(x => x.CreatedAt))
                                    {
                                        t.Cell().Element(BodyCell).Text(line.Description);
                                        t.Cell().Element(BodyCell).AlignRight().Text(Money(line.Amount));
                                    }
                                    t.Cell().Element(TotalCell).Text("Total");
                                    t.Cell().Element(TotalCell).AlignRight().Text(Money(bill.Total));
                                    t.Cell().Element(BodyCell).Text("Paid");
                                    t.Cell().Element(BodyCell).AlignRight().Text(Money(bill.AmountPaid));
                                    t.Cell().Element(TotalCell).Text("Balance due");
                                    t.Cell().Element(TotalCell).AlignRight().Text(Money(bill.Balance));
                                });
                            var active = payments.Where(x => !x.IsVoided).OrderBy(x => x.PaidOn).ToList();
                            if (active.Count > 0)
                                col.Item()
                                    .Column(p =>
                                    {
                                        p.Item().Text("Payments received").SemiBold();
                                        foreach (var x in active)
                                            p.Item().Text($"{Date(x.PaidOn)} · {x.ReceiptNumber} · {Method(x.Method)} · {Money(x.Amount)}").FontSize(9);
                                    });
                            if (!string.IsNullOrWhiteSpace(settings.PaymentInstructions))
                                col.Item()
                                    .Background(Colors.Grey.Lighten4)
                                    .Padding(10)
                                    .Column(p =>
                                    {
                                        p.Item().Text("How to pay").SemiBold();
                                        p.Item().Text(settings.PaymentInstructions).FontSize(9);
                                    });
                        });
                    page.Footer().Element(Footer);
                })
            )
            .GeneratePdf();

    public static byte[] Receipt(BillingSettings settings, Bill bill, BillPayment payment, string unitLabel) =>
        Document
            .Create(doc =>
                doc.Page(page =>
                {
                    Setup(page);
                    page.Header().Element(h => Header(h, settings, "PAYMENT RECEIPT", payment.ReceiptNumber));
                    page.Content()
                        .PaddingVertical(16)
                        .Column(col =>
                        {
                            col.Spacing(14);
                            col.Item()
                                .Element(c =>
                                    Facts(
                                        c,
                                        ("Received on", Date(payment.PaidOn)),
                                        ("Flat", unitLabel),
                                        ("For bill", $"{bill.Number} ({Month(bill.Period)})"),
                                        ("Payment method", Method(payment.Method)),
                                        ("Reference", payment.Reference ?? "-")
                                    )
                                );
                            col.Item()
                                .Background(Colors.Green.Lighten5)
                                .Padding(14)
                                .Row(r =>
                                {
                                    r.RelativeItem().Text("Amount received").FontSize(12).SemiBold();
                                    r.RelativeItem().AlignRight().Text(Money(payment.Amount)).FontSize(16).Bold();
                                });
                            col.Item().Text($"Balance remaining on this bill: {Money(bill.Balance)}").FontSize(10);
                            if (payment.IsVoided)
                                col.Item().Text($"CANCELLED: {payment.VoidReason}").FontColor(Colors.Red.Darken2).Bold();
                        });
                    page.Footer().Element(Footer);
                })
            )
            .GeneratePdf();

    private static void Setup(PageDescriptor page)
    {
        page.Size(PageSizes.A4);
        page.Margin(36);
        page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken4));
    }

    private static void Header(IContainer c, BillingSettings s, string title, string number) =>
        c.BorderBottom(2)
            .BorderColor("#1e3a8a")
            .PaddingBottom(10)
            .Row(row =>
            {
                row.RelativeItem()
                    .Column(col =>
                    {
                        col.Item().Text(s.SocietyName ?? "Housing Society").FontSize(16).Bold().FontColor("#1e3a8a");
                        if (!string.IsNullOrWhiteSpace(s.SocietyAddress))
                            col.Item().Text(s.SocietyAddress).FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                row.ConstantItem(170)
                    .AlignRight()
                    .Column(col =>
                    {
                        col.Item().AlignRight().Text(title).FontSize(12).Bold();
                        col.Item().AlignRight().Text(number).FontSize(10);
                    });
            });

    private static void Facts(IContainer c, params (string Label, string Value)[] facts) =>
        c.Column(col =>
        {
            foreach (var (label, value) in facts)
                col.Item()
                    .Text(t =>
                    {
                        t.Span(label + ": ").FontColor(Colors.Grey.Darken1);
                        t.Span(value).SemiBold();
                    });
        });

    private static void Footer(IContainer c) =>
        c.AlignCenter().Text(t =>
        {
            t.Span("Generated by Dwar · This is a computer-generated document and needs no signature.").FontSize(8).FontColor(Colors.Grey.Darken1);
        });

    private static IContainer HeaderCell(IContainer c) => c.Background("#1e3a8a").Padding(6).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold());

    private static IContainer BodyCell(IContainer c) => c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6);

    private static IContainer TotalCell(IContainer c) => c.Padding(6).DefaultTextStyle(x => x.SemiBold());

    private static string StatusText(Bill b) =>
        b.Status switch
        {
            BillStatuses.Paid => "Paid",
            BillStatuses.PartiallyPaid => "Partly paid",
            BillStatuses.Cancelled => "Cancelled",
            _ => "Unpaid",
        };

    public static string Method(string m) =>
        m switch
        {
            "CHEQUE" => "Cheque",
            "UPI" => "UPI",
            "BANK_TRANSFER" => "Bank transfer",
            "CARD" => "Card",
            "OTHER" => "Other",
            _ => "Cash",
        };
}
