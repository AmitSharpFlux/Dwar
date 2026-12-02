using System.ComponentModel.DataAnnotations;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Dwar.Resident.Api.Modules.Gate.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Gate.Controllers;

/// <summary>
/// Gate desk (security guards, GATE_ENTRY_MANAGE) and gate records for managers (GATE_LOGS_VIEW, DAILY_HELP_MANAGE).
/// Each call is limited to one community the caller may access with that permission.
/// </summary>
[ApiController, Route("api/gate"), Authorize]
public sealed class GateController(GateDeskService desk, IExternalDirectory external) : ControllerBase
{
    /// <summary>Communities where the signed-in user may work the gate.</summary>
    [HttpGet("my-communities"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> MyCommunities(CancellationToken ct)
    {
        var all = await external.MyCommunitiesAsync(ct);
        var allowed = new List<GateCommunityDto>();
        foreach (var x in all)
            if (await external.CommunityAccessibleAsync(x.CommunityId, ct))
                allowed.Add(x);
        return Ok(ApiResponse<IReadOnlyCollection<GateCommunityDto>>.Ok(allowed));
    }

    [HttpGet("units"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Units(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(100)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.SearchUnitsAsync(organizationId, communityId, search, page, pageSize, ct));

    // ----- visitors -----

    [HttpPost("visits"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> WalkIn(WalkInRequest r, CancellationToken ct) =>
        this.ToAction(await desk.WalkInAsync(r, this.UserId(), ct), 201);

    [HttpGet("visits/active"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Active([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await desk.ActiveAsync(organizationId, communityId, ct));

    [HttpGet("visits"), Authorize(Policy = PermissionCodes.GateLogsView)]
    public async Task<IActionResult> Log(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(30)] string? status,
        [FromQuery, StringLength(30)] string? visitorType,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery, StringLength(100)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.LogAsync(organizationId, communityId, status, visitorType, from, to, search, page, pageSize, ct));

    [HttpPost("visits/{id:guid}/check-in"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> CheckIn(Guid id, CheckInRequest r, CancellationToken ct) =>
        this.ToAction(await desk.CheckInAsync(id, r, this.UserId(), ct));

    [HttpPost("visits/{id:guid}/check-out"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> CheckOut(Guid id, CommunityOnlyRequest r, CancellationToken ct) =>
        this.ToAction(await desk.CheckOutAsync(id, r, this.UserId(), ct));

    [HttpPost("visits/{id:guid}/collect"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Collect(Guid id, CodeRequest r, CancellationToken ct) =>
        this.ToAction(await desk.CollectAsync(id, r, this.UserId(), ct));

    // ----- codes and passes -----

    [HttpPost("verify-code"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Verify(CodeRequest r, CancellationToken ct) => this.ToAction(await desk.VerifyCodeAsync(r, ct));

    [HttpPost("passes/{id:guid}/check-in"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> PassCheckIn(Guid id, PassCheckInRequest r, CancellationToken ct) =>
        this.ToAction(await desk.PassCheckInAsync(id, r, this.UserId(), ct));

    [HttpGet("passes"), Authorize(Policy = PermissionCodes.GateLogsView)]
    public async Task<IActionResult> Passes(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery] bool activeOnly = false,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.PassesAsync(organizationId, communityId, activeOnly, page, pageSize, ct));

    // ----- daily help -----

    [HttpPost("daily-help/{id:guid}/attendance"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> ToggleAttendance(Guid id, CommunityOnlyRequest r, CancellationToken ct) =>
        this.ToAction(await desk.HelpAttendanceToggleAsync(id, r, this.UserId(), ct));

    [HttpGet("daily-help/inside"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Inside([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await desk.HelpersInsideAsync(organizationId, communityId, ct));

    [HttpGet("daily-help"), Authorize(Policy = PermissionCodes.GateLogsView)]
    public async Task<IActionResult> Helpers(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(100)] string? search,
        [FromQuery] bool includeInactive = false,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.HelpersAsync(organizationId, communityId, search, includeInactive, page, pageSize, ct));

    [HttpPost("daily-help"), Authorize(Policy = PermissionCodes.DailyHelpManage)]
    public async Task<IActionResult> CreateHelper(AdminDailyHelpRequest r, CancellationToken ct) =>
        this.ToAction(await desk.CreateHelperAsync(r, this.UserId(), ct), 201);

    [HttpPut("daily-help/{id:guid}"), Authorize(Policy = PermissionCodes.DailyHelpManage)]
    public async Task<IActionResult> UpdateHelper(Guid id, AdminDailyHelpRequest r, CancellationToken ct) =>
        this.ToAction(await desk.UpdateHelperAsync(id, r, this.UserId(), ct));

    [HttpDelete("daily-help/{id:guid}"), Authorize(Policy = PermissionCodes.DailyHelpManage)]
    public async Task<IActionResult> DeactivateHelper(
        Guid id,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        CancellationToken ct
    ) => this.ToAction(await desk.SetHelperActiveAsync(id, organizationId, communityId, false, this.UserId(), ct));

    [HttpPost("daily-help/{id:guid}/reactivate"), Authorize(Policy = PermissionCodes.DailyHelpManage)]
    public async Task<IActionResult> ReactivateHelper(
        Guid id,
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        CancellationToken ct
    ) => this.ToAction(await desk.SetHelperActiveAsync(id, organizationId, communityId, true, this.UserId(), ct));

    [HttpGet("attendance"), Authorize(Policy = PermissionCodes.GateLogsView)]
    public async Task<IActionResult> Attendance(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery] Guid? dailyHelpId,
        [FromQuery] DateOnly? date,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.AttendanceAsync(organizationId, communityId, dailyHelpId, date, page, pageSize, ct));

    // ----- vehicles -----

    [HttpGet("vehicles"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Vehicles(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(20)] string? number,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.VehiclesAsync(organizationId, communityId, number, page, pageSize, ct));

    [HttpGet("vehicles/registry"), Authorize(Policy = PermissionCodes.GateLogsView)]
    public async Task<IActionResult> VehicleRegistry(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(20)] string? number,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.VehiclesAsync(organizationId, communityId, number, page, pageSize, ct));

    // ----- alerts -----

    [HttpGet("alerts"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> OpenAlerts([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await desk.AlertsAsync(organizationId, communityId, true, 1, 50, ct));

    [HttpGet("alerts/history"), Authorize(Policy = PermissionCodes.GateLogsView)]
    public async Task<IActionResult> AlertHistory(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery] bool openOnly = false,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => this.ToAction(await desk.AlertsAsync(organizationId, communityId, openOnly, page, pageSize, ct));

    [HttpPost("alerts/{id:guid}/acknowledge"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Acknowledge(Guid id, CommunityOnlyRequest r, CancellationToken ct) =>
        this.ToAction(await desk.UpdateAlertAsync(id, r, AlertStatuses.Acknowledged, this.UserId(), ct));

    [HttpPost("alerts/{id:guid}/resolve"), Authorize(Policy = PermissionCodes.GateEntryManage)]
    public async Task<IActionResult> Resolve(Guid id, CommunityOnlyRequest r, CancellationToken ct) =>
        this.ToAction(await desk.UpdateAlertAsync(id, r, AlertStatuses.Resolved, this.UserId(), ct));
}
