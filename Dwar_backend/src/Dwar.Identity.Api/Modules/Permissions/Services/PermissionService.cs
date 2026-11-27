using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Permissions.Dtos;
using Dwar.Identity.Api.Modules.Permissions.Repositories;

namespace Dwar.Identity.Api.Modules.Permissions.Services;

public sealed class PermissionService(IPermissionRepository repository) : IPermissionService
{
    public async Task<PagedResult<PermissionDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
        var (items, total) = await repository.SearchAsync(search, page, pageSize, ct);
        return new()
        {
            Items = items.Select(x => new PermissionDto(x.Id, x.Code, x.Name, x.IsActive)).ToArray(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }
}
