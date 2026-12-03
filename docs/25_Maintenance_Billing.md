# Maintenance billing

Monthly maintenance = **flat area (sq ft) × the community's rate per sq ft**. Payments are recorded by the society
office (cash, UPI, bank transfer, cheque, card); online payment (e.g. Razorpay) can be added later.

## Set-up (web → Billing → Settings, needs `BILLING_MANAGE`)

1. Enter each flat's **Area (sq ft)** on the Units page. Flats without an area are not billed (the generate dialog lists them).
2. Billing settings per community:
   - Rate per sq ft per month, days to pay (due date = bill date + days), billing day (1–28), automatic generation.
   - Late fee: none, a fixed amount, or a percent of the unpaid amount, added once after the due date + grace days.
   - Reminders: N days before the due date, and every N days while overdue (at most 6).
   - Society name and address (printed on PDFs) and "How residents can pay" (UPI id, bank details, office hours),
     shown on every bill, in the app and in emails.

## Monthly flow

- **Generate bills** for a month (button, or automatically on the billing day). One bill per flat per month; running
  it again only bills flats that were missing. Numbers: `MB-yyyyMM-0001`.
- Each bill gets a **PDF**; residents of the flat get an in-app/push notification and an **email with the PDF**, in
  their language.
- **Record payment** on the bill page (partial payments allowed, up to the balance; UPI/cheque/bank need a reference).
  The resident gets a **receipt PDF** (`RC-000001`) by email and in the app. The bill PDF is regenerated.
- **Cancel payment** (bounced cheque, mistake) re-opens the balance; the receipt PDF is marked cancelled.
- **Cancel bill** (only with no payments) — the month can then be generated again for that flat.
- **Waive late fee** removes it; it is not added again.
- Background job (every 30 min): automatic bills, late fees, reminders.

Reports on the Billing page: billed and collected per month, outstanding (all months), overdue, payments list,
dues by flat.

## Permissions

`BILLING_VIEW` (see bills, payments, dues) and `BILLING_MANAGE` (everything else). Both are granted to Admin;
the demo "Community Manager" role has both. Residents need no permission: they see the bills of the flats they live in
(Android app → Home → Maintenance).

## API

Staff (`organizationId` + `communityId` on every call): `GET/PUT /api/resident/billing/settings`, `GET summary?period=`,
`GET generate/preview?period=`, `POST generate`, `GET bills` (period, status = UNPAID/OVERDUE/PAID/CANCELLED, search),
`GET bills/{id}`, `POST bills/{id}/payments | cancel | waive-late-fee`, `POST payments/{id}/void`, `GET payments`,
`GET dues`.

Residents: `GET /api/resident/me/billing`, `GET /api/resident/me/billing/bills/{id}`.

## PDFs

Made with QuestPDF under its **Community licence** (free for organisations under USD 1M annual revenue; above that a
paid licence is needed). Amounts are printed as "Rs." because the standard PDF fonts have no ₹ sign. PDFs are stored
like other files (`App_Data/uploads/billing-document/…`, S3 later) and shared through signed links.
