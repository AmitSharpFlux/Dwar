using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Permissions.Dtos;

namespace Dwar.Identity.Api.Modules.Permissions.Services;

public interface IPermissionService
{
    Task<PagedResult<PermissionDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct);
}
