using System.ComponentModel.DataAnnotations;
using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Dropdowns.Dtos;
using Dwar.Identity.Api.Modules.Dropdowns.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Modules.Dropdowns.Controllers;

[ApiController, Route("api/dropdowns"), Authorize]
public sealed class DropdownsController(IServiceProvider serviceProvider, IdentityDbContext db) : ControllerBase
{
    /// <param name="ids">Optional comma-separated ids. When given, returns exactly those options (including inactive ones)
    /// so a client can display the label of an already-selected value.</param>
    [HttpGet("{key}")]
    public async Task<IActionResult> Get(
        string key,
        [FromQuery, StringLength(200)] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(4000)] string? ids = null,
        CancellationToken ct = default
    )
    {
        var provider = serviceProvider.GetKeyedService<IDropdownProvider>(key);
        if (provider is null)
            return NotFound(ApiResponse<object>.Fail($"No dropdown registered for key '{key}'."));
        if (ids is not null)
        {
            var wanted = DropdownIds.Parse(ids);
            IReadOnlyCollection<DropdownItemDto> items = key switch
            {
                "users" => await db
                    .Users.AsNoTracking()
                    .Where(x => wanted.Contains(x.Id))
                    .Select(x => new DropdownItemDto(x.Id.ToString(), x.Email))
                    .ToListAsync(ct),
                "roles" => await db
                    .Roles.AsNoTracking()
                    .Where(x => wanted.Contains(x.Id))
                    .Select(x => new DropdownItemDto(x.Id.ToString(), x.Name))
                    .ToListAsync(ct),
                "permissions" => await db
                    .Permissions.AsNoTracking()
                    .Where(x => wanted.Contains(x.Id))
                    .Select(x => new DropdownItemDto(x.Id.ToString(), x.Name))
                    .ToListAsync(ct),
                _ => [],
            };
            return Ok(ApiResponse<PagedResult<DropdownItemDto>>.Ok(DropdownIds.Page(items)));
        }
        var result = await provider.GetItemsAsync(search, page, pageSize, ct);
        return Ok(ApiResponse<PagedResult<DropdownItemDto>>.Ok(result));
    }
}

public static class DropdownIds
{
    public const int Max = 100;

    public static Guid[] Parse(string ids) =>
        ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => Guid.TryParse(x, out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .Take(Max)
            .ToArray();

    public static PagedResult<DropdownItemDto> Page(IReadOnlyCollection<DropdownItemDto> items) =>
        new()
        {
            Items = items.ToArray(),
            TotalCount = items.Count,
            Page = 1,
            PageSize = Math.Max(items.Count, 1),
        };
}
