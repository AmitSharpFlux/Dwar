using Dwar.Identity.Api.Modules.Auth.Entities;

namespace Dwar.Identity.Api.Modules.Users.Repositories;

public interface IUserRepository
{
    Task<(IReadOnlyCollection<User> Items, int TotalCount)> SearchAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<Role?> GetActiveRoleAsync(Guid roleId, CancellationToken ct);
    Task<UserRole?> GetUserRoleAsync(Guid userId, Guid roleId, CancellationToken ct);
    void AddUserRole(UserRole userRole);
}
