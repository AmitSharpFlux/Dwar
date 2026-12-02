using System.ComponentModel.DataAnnotations;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Gate.Controllers;

/// <summary>The resident's gate features. Any signed-in user, limited to the flats they live in.</summary>
[ApiController, Route("api/me/gate"), Authorize]
public sealed class MyGateController(ResidentGateService gate) : ControllerBase
{
    [HttpGet("units")]
    public async Task<IActionResult> Units(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyCollection<GateUnitDto>>.Ok(await gate.MyUnitsAsync(this.UserId(), ct)));

    [HttpGet("visits")]
    public async Task<IActionResult> Visits(
        [FromQuery] bool pendingOnly = false,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => Ok(ApiResponse<PagedResult<GateVisitDto>>.Ok(await gate.VisitsAsync(this.UserId(), pendingOnly, page, pageSize, ct)));

    [HttpPost("visits/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct) =>
        this.ToAction(await gate.DecideAsync(this.UserId(), id, true, null, ct));

    [HttpPost("visits/{id:guid}/deny")]
    public async Task<IActionResult> Deny(Guid id, DecisionRequest? r, CancellationToken ct) =>
        this.ToAction(await gate.DecideAsync(this.UserId(), id, false, r?.Reason, ct));

    [HttpGet("passes")]
    public async Task<IActionResult> Passes(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => Ok(ApiResponse<PagedResult<GatePassDto>>.Ok(await gate.PassesAsync(this.UserId(), page, pageSize, ct)));

    [HttpPost("passes")]
    public async Task<IActionResult> CreatePass(PassRequest r, CancellationToken ct) =>
        this.ToAction(await gate.CreatePassAsync(this.UserId(), r, ct), 201);

    [HttpPost("passes/{id:guid}/cancel")]
    public async Task<IActionResult> CancelPass(Guid id, CancellationToken ct) =>
        this.ToAction(await gate.CancelPassAsync(this.UserId(), id, ct));

    [HttpGet("daily-help")]
    public async Task<IActionResult> Helpers(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyCollection<DailyHelpDto>>.Ok(await gate.HelpersAsync(this.UserId(), ct)));

    [HttpPost("daily-help")]
    public async Task<IActionResult> AddHelper(MyDailyHelpRequest r, CancellationToken ct) =>
        this.ToAction(await gate.AddHelperAsync(this.UserId(), r, ct), 201);

    [HttpDelete("daily-help/{id:guid}")]
    public async Task<IActionResult> RemoveHelper(Guid id, [FromQuery] Guid unitId, CancellationToken ct) =>
        this.ToAction(await gate.RemoveHelperAsync(this.UserId(), id, unitId, ct));

    [HttpGet("daily-help/{id:guid}/attendance")]
    public async Task<IActionResult> HelperAttendance(
        Guid id,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await gate.HelperAttendanceAsync(this.UserId(), id, page, pageSize, ct));

    [HttpGet("vehicles")]
    public async Task<IActionResult> Vehicles(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyCollection<VehicleDto>>.Ok(await gate.VehiclesAsync(this.UserId(), ct)));

    [HttpPost("vehicles")]
    public async Task<IActionResult> AddVehicle(VehicleRequest r, CancellationToken ct) =>
        this.ToAction(await gate.AddVehicleAsync(this.UserId(), r, ct), 201);

    [HttpDelete("vehicles/{id:guid}")]
    public async Task<IActionResult> RemoveVehicle(Guid id, CancellationToken ct) =>
        this.ToAction(await gate.RemoveVehicleAsync(this.UserId(), id, ct));

    [HttpGet("alerts")]
    public async Task<IActionResult> Alerts(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyCollection<GateAlertDto>>.Ok(await gate.MyAlertsAsync(this.UserId(), ct)));

    [HttpPost("alerts")]
    public async Task<IActionResult> RaiseAlert(AlertRequest r, CancellationToken ct) =>
        this.ToAction(await gate.RaiseAlertAsync(this.UserId(), r, ct), 201);
}

/// <summary>The signed-in user's in-app notifications (gate requests, approvals, alerts…).</summary>
[ApiController, Route("api/me/notifications"), Authorize]
public sealed class MyNotificationsController(ResidentDbContext db, TimeProvider clock, NotificationTexts texts) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] bool unreadOnly = false,
        [FromQuery, StringLength(10)] string? language = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        var user = this.UserId();
        var q = db.InternalNotifications.AsNoTracking().Where(x => x.RecipientUserId == user && x.IsActive);
        if (unreadOnly)
            q = q.Where(x => x.ReadAt == null);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        // Texts in the language the app asks for (en, mr, hi); older notifications without templates stay in English.
        var lang = NotificationTexts.NormalizeLanguage(language);
        var items = rows.Select(x =>
            {
                var args = Notifications.Services.Notifications.ParseArgs(x.MessageArgs);
                return new NotificationDto(
                    x.Id,
                    x.EventCode,
                    texts.Render(x.TitleKey ?? x.Title, args, lang),
                    texts.Render(x.MessageKey ?? x.Message, args, lang),
                    x.RelatedEntityType,
                    x.RelatedEntityId,
                    x.CreatedAt,
                    x.ReadAt
                );
            })
            .ToList();
        return Ok(
            ApiResponse<PagedResult<NotificationDto>>.Ok(
                new()
                {
                    Items = items,
                    TotalCount = total,
                    Page = page,
                    PageSize = pageSize,
                }
            )
        );
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
    {
        var user = this.UserId();
        var count = await db.InternalNotifications.CountAsync(x => x.RecipientUserId == user && x.IsActive && x.ReadAt == null, ct);
        return Ok(ApiResponse<object>.Ok(new { count }));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var user = this.UserId();
        var n = await db.InternalNotifications.SingleOrDefaultAsync(x => x.Id == id && x.RecipientUserId == user && x.IsActive, ct);
        if (n is null)
            return NotFound(ApiResponse<object>.Fail("Notification not found."));
        n.ReadAt ??= clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { id }));
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var user = this.UserId();
        var unread = await db.InternalNotifications.Where(x => x.RecipientUserId == user && x.IsActive && x.ReadAt == null).ToListAsync(ct);
        var now = clock.GetUtcNow();
        foreach (var n in unread)
            n.ReadAt = now;
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { count = unread.Count }, "All notifications marked as read."));
    }
}
