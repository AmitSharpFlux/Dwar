using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Common.Authorization;
using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Organizations.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Modules.Organizations.Controllers;

[ApiController, Route("api/dropdowns/organizations"), Authorize(Policy = PermissionCodes.OrganizationsView)]
public sealed class OrganizationDropdownsController(IOrganizationRepository repository, OrganizationDbContext db) : ControllerBase
{
    private static readonly Guid ActiveStatus = Guid.Parse("40000000-0000-0000-0000-000000000002");

    /// <param name="ids">Optional comma-separated ids; returns those organizations (active or not) the caller is a member of.</param>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<OrganizationDropdownItemDto>>>> Get(
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(4000)] string? ids = null,
        CancellationToken ct = default
    )
    {
        var userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
            ? id
            : throw new UnauthorizedAccessException();
        if (ids is not null)
        {
            var wanted = DropdownIds.Parse(ids);
            var found = await db
                .Organizations.AsNoTracking()
                .Where(x =>
                    wanted.Contains(x.Id)
                    && x.Memberships.Any(m => m.UserId == userId && m.IsActive && (m.RoleId == Guid.Empty || m.StatusId == ActiveStatus))
                )
                .Select(x => new OrganizationDropdownItemDto(x.Id.ToString(), x.Name))
                .ToListAsync(ct);
            return Ok(ApiResponse<PagedResult<OrganizationDropdownItemDto>>.Ok(DropdownIds.Page(found)));
        }
        var (items, total) = await repository.SearchAccessibleAsync(userId, search, page, pageSize, ct);
        return Ok(
            ApiResponse<PagedResult<OrganizationDropdownItemDto>>.Ok(
                new()
                {
                    Items = items.Select(x => new OrganizationDropdownItemDto(x.Id.ToString(), x.Name)).ToArray(),
                    TotalCount = total,
                    Page = page,
                    PageSize = pageSize,
                }
            )
        );
    }
}

public sealed record OrganizationDropdownItemDto(string Value, string Label);

public static class DropdownIds
{
    public static Guid[] Parse(string ids) =>
        ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => Guid.TryParse(x, out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .Take(100)
            .ToArray();

    public static PagedResult<T> Page<T>(IReadOnlyCollection<T> items) =>
        new()
        {
            Items = items.ToArray(),
            TotalCount = items.Count,
            Page = 1,
            PageSize = Math.Max(items.Count, 1),
        };
}
