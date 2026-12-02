using System.ComponentModel.DataAnnotations;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Gate.Controllers;
using Dwar.Resident.Api.Modules.Helpdesk.Dtos;
using Dwar.Resident.Api.Modules.Helpdesk.Entities;
using Dwar.Resident.Api.Modules.Helpdesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Helpdesk.Controllers;

/// <summary>
/// Helpdesk for community staff. Access is checked per community from the user's role there:
/// HELPDESK_VIEW (all tickets, read only), HELPDESK_MANAGE (everything), HELPDESK_WORK (tickets assigned to them).
/// </summary>
[ApiController, Route("api/helpdesk"), Authorize]
public sealed class HelpdeskController(HelpdeskService helpdesk) : ControllerBase
{
    [HttpGet("options"), AllowAnonymous]
    public IActionResult Options() =>
        Ok(ApiResponse<HelpdeskOptionsDto>.Ok(new(TicketCategories.All, TicketPriorities.All, TicketStatuses.All.ToArray())));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await helpdesk.SummaryAsync(organizationId, communityId, this.UserId(), ct));

    [HttpGet("tickets")]
    public async Task<IActionResult> List(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery] TicketFilter filter,
        CancellationToken ct
    ) => this.ToAction(await helpdesk.ListAsync(organizationId, communityId, filter, this.UserId(), ct));

    [HttpGet("tickets/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await helpdesk.StaffDetailAsync(id, organizationId, communityId, this.UserId(), ct));

    [HttpPost("tickets")]
    public async Task<IActionResult> Create(StaffTicketRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.StaffCreateAsync(r, this.UserId(), ct), 201);

    [HttpPost("tickets/{id:guid}/assign")]
    public async Task<IActionResult> Assign(Guid id, AssignRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.AssignAsync(id, r, this.UserId(), ct));

    [HttpPost("tickets/{id:guid}/status")]
    public async Task<IActionResult> Status(Guid id, StatusRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.StaffStatusAsync(id, r, this.UserId(), ct));

    [HttpPost("tickets/{id:guid}/priority")]
    public async Task<IActionResult> Priority(Guid id, PriorityRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.PriorityAsync(id, r, this.UserId(), ct));

    [HttpPost("tickets/{id:guid}/comments")]
    public async Task<IActionResult> Comment(Guid id, StaffCommentRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.StaffCommentAsync(id, r, this.UserId(), ct), 201);

    /// <summary>Staff who can be assigned tickets in the community.</summary>
    [HttpGet("staff")]
    public async Task<IActionResult> Staff([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct) =>
        this.ToAction(await helpdesk.StaffMembersAsync(organizationId, communityId, this.UserId(), ct));
}

/// <summary>Residents' helpdesk: tickets for the flats they live in.</summary>
[ApiController, Route("api/me/helpdesk"), Authorize]
public sealed class MyHelpdeskController(HelpdeskService helpdesk) : ControllerBase
{
    [HttpGet("tickets")]
    public async Task<IActionResult> List(
        [FromQuery] bool activeOnly = false,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    ) => Ok(ApiResponse<PagedResult<TicketDto>>.Ok(await helpdesk.MyTicketsAsync(this.UserId(), activeOnly, page, pageSize, ct)));

    [HttpPost("tickets")]
    public async Task<IActionResult> Create(MyTicketRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.MyCreateAsync(r, this.UserId(), ct), 201);

    [HttpGet("tickets/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => this.ToAction(await helpdesk.MyDetailAsync(id, this.UserId(), ct));

    [HttpPost("tickets/{id:guid}/comments")]
    public async Task<IActionResult> Comment(Guid id, CommentRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.MyCommentAsync(id, r, this.UserId(), ct), 201);

    [HttpPost("tickets/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct) => this.ToAction(await helpdesk.MyCancelAsync(id, this.UserId(), ct));

    /// <summary>The resident confirms the problem is fixed: the ticket closes.</summary>
    [HttpPost("tickets/{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct) => this.ToAction(await helpdesk.MyConfirmAsync(id, this.UserId(), ct));

    [HttpPost("tickets/{id:guid}/reopen")]
    public async Task<IActionResult> Reopen(Guid id, ReasonRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.MyReopenAsync(id, r, this.UserId(), ct));

    [HttpPost("tickets/{id:guid}/rate")]
    public async Task<IActionResult> Rate(Guid id, RatingRequest r, CancellationToken ct) =>
        this.ToAction(await helpdesk.MyRateAsync(id, r, this.UserId(), ct));
}
