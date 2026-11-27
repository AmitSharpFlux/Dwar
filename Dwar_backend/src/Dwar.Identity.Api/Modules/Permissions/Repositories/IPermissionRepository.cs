using Dwar.Identity.Api.Modules.Auth.Entities;

namespace Dwar.Identity.Api.Modules.Permissions.Repositories;

public interface IPermissionRepository
{
    Task<(IReadOnlyCollection<Permission> Items, int TotalCount)> SearchAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<(IReadOnlyCollection<Permission> Items, int TotalCount)> SearchActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    );
}
