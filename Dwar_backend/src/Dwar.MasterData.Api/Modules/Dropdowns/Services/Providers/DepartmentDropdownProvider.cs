using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Modules.Departments.Repositories;
using Dwar.MasterData.Api.Modules.Dropdowns.Dtos;

namespace Dwar.MasterData.Api.Modules.Dropdowns.Services.Providers;

public sealed class DepartmentDropdownProvider(IDepartmentRepository repository) : IDropdownProvider
{
    public async Task<PagedResult<DropdownItemDto>> GetItemsAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var (items, totalCount) = await repository.SearchActiveAsync(search, page, pageSize, ct);
        return new PagedResult<DropdownItemDto>
        {
            Items = items.Select(x => new DropdownItemDto(x.Id.ToString(), x.Name)).ToArray(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }
}
