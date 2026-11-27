using System.ComponentModel.DataAnnotations;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Auditing.Controllers;

public sealed record AuditEventDto(
    Guid Id,
    string Action,
    Guid ActorUserId,
    Guid? ResidentId,
    Guid? UnitId,
    Guid? AssignmentId,
    string? BeforeValues,
    string? AfterValues,
    DateTimeOffset OccurredAt
);

/// <summary>Read-only activity log of resident and unit-assignment changes within one community.</summary>
[ApiController, Route("api/audit-events"), Authorize(Policy = PermissionCodes.ResidentReportsView)]
public sealed class AuditEventsController(ResidentDbContext db, IExternalDirectory external) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery] Guid? residentId,
        [FromQuery, StringLength(100)] string? action,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        if (!await external.OrganizationAccessibleAsync(organizationId, ct) || !await external.CommunityAccessibleAsync(communityId, ct))
            return NotFound(ApiResponse<object>.Fail("Community is not accessible."));
        var q = db.ResidentAuditEvents.AsNoTracking().Where(x => x.OrganizationId == organizationId && x.CommunityId == communityId);
        if (residentId.HasValue)
            q = q.Where(x => x.ResidentId == residentId);
        if (!string.IsNullOrWhiteSpace(action))
            q = q.Where(x => x.Action == action.Trim());
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.OccurredAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AuditEventDto(
                x.Id,
                x.Action,
                x.ActorUserId,
                x.ResidentId,
                x.UnitId,
                x.AssignmentId,
                x.BeforeValues,
                x.AfterValues,
                x.OccurredAt
            ))
            .ToListAsync(ct);
        return Ok(
            ApiResponse<PagedResult<AuditEventDto>>.Ok(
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

    /// <summary>Distinct action names recorded in the community, for the filter dropdown.</summary>
    [HttpGet("actions")]
    public async Task<IActionResult> Actions([FromQuery] Guid organizationId, [FromQuery] Guid communityId, CancellationToken ct)
    {
        if (!await external.OrganizationAccessibleAsync(organizationId, ct) || !await external.CommunityAccessibleAsync(communityId, ct))
            return NotFound(ApiResponse<object>.Fail("Community is not accessible."));
        var actions = await db
            .ResidentAuditEvents.AsNoTracking()
            .Where(x => x.OrganizationId == organizationId && x.CommunityId == communityId)
            .Select(x => x.Action)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<string>>.Ok(actions));
    }
}
