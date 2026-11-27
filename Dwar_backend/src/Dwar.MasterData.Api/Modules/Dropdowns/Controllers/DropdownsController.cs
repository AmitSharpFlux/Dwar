using System.ComponentModel.DataAnnotations;
using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Common.Authorization;
using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Dropdowns.Dtos;
using Dwar.MasterData.Api.Modules.Dropdowns.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Modules.Dropdowns.Controllers;

[ApiController, Route("api/dropdowns"), Authorize]
public sealed class DropdownsController(
    IServiceProvider serviceProvider,
    IGenericLookupDropdownService genericLookupDropdownService,
    IAuthorizationService authorizationService,
    MasterDataDbContext db
) : ControllerBase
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
        var normalizedKey = key.Trim().ToLowerInvariant();
        var provider = serviceProvider.GetKeyedService<IDropdownProvider>(normalizedKey);

        var requiredPermission =
            provider is not null && normalizedKey == "departments" ? PermissionCodes.DepartmentsView : PermissionCodes.LookupValuesView;
        var authorization = await authorizationService.AuthorizeAsync(User, requiredPermission);
        if (!authorization.Succeeded)
            return Forbid();

        if (ids is not null)
            return Ok(ApiResponse<PagedResult<DropdownItemDto>>.Ok(await GetByIdsAsync(normalizedKey, provider is not null, ids, ct)));

        var result = provider is not null
            ? await provider.GetItemsAsync(search, page, pageSize, ct)
            : await genericLookupDropdownService.GetItemsAsync(key, search, page, pageSize, ct);
        if (result is null)
            return NotFound(ApiResponse<object>.Fail($"No active dropdown source found for key '{key}'."));

        return Ok(ApiResponse<PagedResult<DropdownItemDto>>.Ok(result));
    }

    private async Task<PagedResult<DropdownItemDto>> GetByIdsAsync(string key, bool isProvider, string ids, CancellationToken ct)
    {
        var wanted = ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => Guid.TryParse(x, out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .Take(100)
            .ToArray();
        List<DropdownItemDto> items;
        if (isProvider && key == "departments")
        {
            items = await db
                .Departments.AsNoTracking()
                .Where(x => wanted.Contains(x.Id))
                .Select(x => new DropdownItemDto(x.Id.ToString(), x.Name))
                .ToListAsync(ct);
        }
        else
        {
            var code = GenericLookupDropdownService.NormalizeKey(key);
            items = code is null
                ? []
                : await db
                    .LookupValues.AsNoTracking()
                    .Where(x => wanted.Contains(x.Id) && x.LookupType.Code == code)
                    .Select(x => new DropdownItemDto(x.Id.ToString(), x.Label))
                    .ToListAsync(ct);
        }
        return new()
        {
            Items = items,
            TotalCount = items.Count,
            Page = 1,
            PageSize = Math.Max(items.Count, 1),
        };
    }
}
