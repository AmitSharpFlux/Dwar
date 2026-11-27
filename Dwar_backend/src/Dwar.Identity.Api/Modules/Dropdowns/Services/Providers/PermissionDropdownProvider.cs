using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Dropdowns.Dtos;
using Dwar.Identity.Api.Modules.Permissions.Repositories;

namespace Dwar.Identity.Api.Modules.Dropdowns.Services.Providers;

public sealed class PermissionDropdownProvider(IPermissionRepository repository) : IDropdownProvider
{
    public async Task<PagedResult<DropdownItemDto>> GetItemsAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, totalCount) = await repository.SearchActiveAsync(search, page, pageSize, ct);

        return new PagedResult<DropdownItemDto>
        {
            Items = items.Select(permission => new DropdownItemDto(permission.Id.ToString(), permission.Name)).ToArray(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    private static (int Page, int PageSize) NormalizePage(int page, int pageSize) => (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
}
