using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Users.Dtos;

namespace Dwar.Identity.Api.Modules.Users.Services;

public interface IUserService
{
    Task<PagedResult<UserDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<UserDto?> UpdateAsync(Guid id, UserUpdateDto request, Guid? actorId, CancellationToken ct);
    Task<bool> AssignRoleAsync(Guid id, Guid roleId, Guid? actorId, CancellationToken ct);
    Task<bool> RemoveRoleAsync(Guid id, Guid roleId, Guid? actorId, CancellationToken ct);
}
