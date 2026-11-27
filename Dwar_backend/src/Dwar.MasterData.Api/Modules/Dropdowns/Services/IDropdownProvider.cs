using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Modules.Dropdowns.Dtos;

namespace Dwar.MasterData.Api.Modules.Dropdowns.Services;

public interface IDropdownProvider
{
    Task<PagedResult<DropdownItemDto>> GetItemsAsync(string? search, int page, int pageSize, CancellationToken ct);
}
