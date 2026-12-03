using System.ComponentModel.DataAnnotations;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Billing.Dtos;
using Dwar.Resident.Api.Modules.Billing.Services;
using Dwar.Resident.Api.Modules.Gate.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Billing.Controllers;

/// <summary>Maintenance billing for the society office. Access per community: BILLING_VIEW to see, BILLING_MANAGE to change.</summary>
[ApiController, Route("api/billing"), Authorize]
public sealed class BillingController(BillingService billing) : ControllerBase
{
    [HttpGet("settings")]
    public async Task<IActionResult> Settings([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await billing.SettingsAsync(organizationId, communityId, ct));

    [HttpPut("settings")]
    public async Task<IActionResult> SaveSettings(BillingSettingsRequest r, CancellationToken ct) =>
        this.ToAction(await billing.SaveSettingsAsync(r, this.UserId(), ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] Guid organizationId, [FromQuery] Guid communityId, [FromQuery] DateOnly period, CancellationToken ct) =>
        this.ToAction(await billing.SummaryAsync(organizationId, communityId, period, ct));

    /// <summary>What generating bills for the month would do (counts, flats without an area, total).</summary>
    [HttpGet("generate/preview")]
    public async Task<IActionResult> Preview([FromQuery] Guid organizationId, [FromQuery] Guid communityId, [FromQuery] DateOnly period, CancellationToken ct) =>
        this.ToAction(await billing.PreviewAsync(organizationId, communityId, period, ct));

    [HttpPost("generate")]
    public async Task<IActionResult> Generate(GenerateRequest r, CancellationToken ct) => this.ToAction(await billing.GenerateAsync(r, this.UserId(), ct), 201);

    [HttpGet("bills")]
    public async Task<IActionResult> Bills([FromQuery] Guid organizationId, [FromQuery] Guid communityId, [FromQuery] BillFilter filter, CancellationToken ct) =>
        this.ToAction(await billing.BillsAsync(organizationId, communityId, filter, ct));

    [HttpGet("bills/{id:guid}")]
    public async Task<IActionResult> Bill(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await billing.BillAsync(id, organizationId, communityId, ct));

    [HttpPost("bills/{id:guid}/payments")]
    public async Task<IActionResult> RecordPayment(Guid id, PaymentRequest r, CancellationToken ct) =>
        this.ToAction(await billing.RecordPaymentAsync(id, r, this.UserId(), ct), 201);

    [HttpPost("bills/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, BillingReasonRequest r, CancellationToken ct) =>
        this.ToAction(await billing.CancelBillAsync(id, r, this.UserId(), ct));

    [HttpPost("bills/{id:guid}/waive-late-fee")]
    public async Task<IActionResult> WaiveLateFee(Guid id, BillingScopeRequest r, CancellationToken ct) =>
        this.ToAction(await billing.WaiveLateFeeAsync(id, r, this.UserId(), ct));

    [HttpPost("payments/{id:guid}/void")]
    public async Task<IActionResult> VoidPayment(Guid id, BillingReasonRequest r, CancellationToken ct) =>
        this.ToAction(await billing.VoidPaymentAsync(id, r, this.UserId(), ct));

    [HttpGet("payments")]
    public async Task<IActionResult> Payments(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery] DateOnly? period,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await billing.PaymentsAsync(organizationId, communityId, period, page, pageSize, ct));

    /// <summary>Outstanding dues per flat, largest first.</summary>
    [HttpGet("dues")]
    public async Task<IActionResult> Dues([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await billing.DuesAsync(organizationId, communityId, ct));
}

/// <summary>A resident's maintenance bills (all flats they live in).</summary>
[ApiController, Route("api/me/billing"), Authorize]
public sealed class MyBillingController(BillingService billing) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Overview(CancellationToken ct) => Ok(ApiResponse<MyBillingDto>.Ok(await billing.MyBillingAsync(this.UserId(), ct)));

    [HttpGet("bills/{id:guid}")]
    public async Task<IActionResult> Bill(Guid id, CancellationToken ct) => this.ToAction(await billing.MyBillAsync(id, this.UserId(), ct));
}
