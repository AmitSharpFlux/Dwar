using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Modules.Users.Repositories;

public sealed class UserRepository(IdentityDbContext db) : IUserRepository
{
    public async Task<(IReadOnlyCollection<User> Items, int TotalCount)> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Email, pattern));
        }
        var total = await query.CountAsync(ct);
        var items = await query
            .Include(x => x.UserRoles.Where(ur => ur.IsActive))
                .ThenInclude(ur => ur.Role)
            .OrderBy(x => x.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<User?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = db.Users.Include(x => x.UserRoles.Where(ur => ur.IsActive)).ThenInclude(ur => ur.Role).AsQueryable();
        if (!tracking)
            query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<Role?> GetActiveRoleAsync(Guid roleId, CancellationToken ct) =>
        db.Roles.SingleOrDefaultAsync(x => x.Id == roleId && x.IsActive, ct);

    public Task<UserRole?> GetUserRoleAsync(Guid userId, Guid roleId, CancellationToken ct) =>
        db.UserRoles.SingleOrDefaultAsync(x => x.UserId == userId && x.RoleId == roleId, ct);

    public void AddUserRole(UserRole userRole) => db.UserRoles.Add(userRole);
}
