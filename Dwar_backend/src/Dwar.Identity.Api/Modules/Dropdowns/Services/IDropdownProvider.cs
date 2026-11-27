using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Dropdowns.Dtos;

namespace Dwar.Identity.Api.Modules.Dropdowns.Services;

public interface IDropdownProvider
{
    Task<PagedResult<DropdownItemDto>> GetItemsAsync(string? search, int page, int pageSize, CancellationToken ct);
}
