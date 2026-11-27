using System.ComponentModel.DataAnnotations;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Dropdowns.Controllers;

public sealed record DropdownItem(string Value, string Label);

[ApiController, Route("api/dropdowns"), Authorize]
public sealed class ResidentDropdownsController(ResidentDbContext db, IExternalDirectory external) : ControllerBase
{
    [HttpGet("buildings"), Authorize(Policy = PermissionCodes.BuildingsView)]
    public Task<IActionResult> Buildings(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(4000)] string? ids = null,
        CancellationToken ct = default
    ) => Items("buildings", organizationId, communityId, search, page, pageSize, ids, ct);

    [HttpGet("units"), Authorize(Policy = PermissionCodes.UnitsView)]
    public Task<IActionResult> Units(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid communityId,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(4000)] string? ids = null,
        CancellationToken ct = default
    ) => Items("units", organizationId, communityId, search, page, pageSize, ids, ct);

    private async Task<IActionResult> Items(string type, Guid o, Guid c, string? s, int p, int ps, string? ids, CancellationToken ct)
    {
        var wanted = ids is null
            ? null
            : ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => Guid.TryParse(x, out var id) ? id : Guid.Empty)
                .Where(x => x != Guid.Empty)
                .Distinct()
                .Take(100)
                .ToArray();
        if (!await external.OrganizationAccessibleAsync(o, ct) || !await external.CommunityAccessibleAsync(c, ct))
            return NotFound();
        if (type == "buildings")
        {
            var q = db.Buildings.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && (wanted != null || x.IsActive));
            if (wanted is not null)
                q = q.Where(x => wanted.Contains(x.Id));
            else if (!string.IsNullOrWhiteSpace(s))
            {
                var pattern = $"%{s.Trim()}%";
                q = q.Where(x => EF.Functions.ILike(x.Name, pattern) || EF.Functions.ILike(x.Code, pattern));
            }
            var count = await q.CountAsync(ct);
            var items = await q.OrderBy(x => x.Name)
                .Skip((p - 1) * ps)
                .Take(ps)
                .Select(x => new DropdownItem(x.Id.ToString(), x.Name))
                .ToArrayAsync(ct);
            return Ok(
                ApiResponse<PagedResult<DropdownItem>>.Ok(
                    new()
                    {
                        Items = items,
                        TotalCount = count,
                        Page = p,
                        PageSize = ps,
                    }
                )
            );
        }
        else
        {
            var q = db.Units.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && (wanted != null || x.IsActive));
            if (wanted is not null)
                q = q.Where(x => wanted.Contains(x.Id));
            else if (!string.IsNullOrWhiteSpace(s))
            {
                var pattern = $"%{s.Trim()}%";
                q = q.Where(x => EF.Functions.ILike(x.UnitNumber, pattern));
            }
            var count = await q.CountAsync(ct);
            var items = await q.OrderBy(x => x.UnitNumber)
                .Skip((p - 1) * ps)
                .Take(ps)
                .Select(x => new DropdownItem(x.Id.ToString(), x.UnitNumber))
                .ToArrayAsync(ct);
            return Ok(
                ApiResponse<PagedResult<DropdownItem>>.Ok(
                    new()
                    {
                        Items = items,
                        TotalCount = count,
                        Page = p,
                        PageSize = ps,
                    }
                )
            );
        }
    }
}
