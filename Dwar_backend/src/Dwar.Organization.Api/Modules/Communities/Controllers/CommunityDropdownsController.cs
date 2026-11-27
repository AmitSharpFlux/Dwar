using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Modules.Communities.Controllers;

[ApiController, Route("api/dropdowns/communities"), Authorize]
public sealed class CommunityDropdownsController(OrganizationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<Item>>>> Get(
        [FromQuery] Guid organizationId,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(4000)] string? ids = null,
        [FromQuery] bool memberOnly = false,
        CancellationToken ct = default
    )
    {
        var user = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        var q = db
            .Communities.AsNoTracking()
            .Where(x =>
                x.OrganizationId == organizationId
                && (ids != null || x.IsActive)
                && x.Organization.Memberships.Any(m =>
                    m.UserId == user && m.IsActive && m.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002")
                )
            );
        // memberOnly: only communities the caller holds an active community membership in (the tenant-context selector),
        // so staff do not see communities they cannot open. Admin screens that assign members use the full list.
        if (memberOnly)
            q = q.Where(x =>
                db.CommunityMemberships.Any(m =>
                    m.CommunityId == x.Id
                    && m.UserId == user
                    && m.IsActive
                    && m.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002")
                )
            );
        if (ids is not null)
        {
            var wanted = Dwar.Organization.Api.Modules.Organizations.Controllers.DropdownIds.Parse(ids);
            q = q.Where(x => wanted.Contains(x.Id));
        }
        else if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search.Trim()}%";
            q = q.Where(x => EF.Functions.ILike(x.Name, p) || EF.Functions.ILike(x.Code, p));
        }
        var count = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new Item(x.Id.ToString(), x.Name))
            .ToListAsync(ct);
        return Ok(
            ApiResponse<PagedResult<Item>>.Ok(
                new()
                {
                    Items = items,
                    TotalCount = count,
                    Page = page,
                    PageSize = pageSize,
                }
            )
        );
    }

    public sealed record Item(string Value, string Label);
}
