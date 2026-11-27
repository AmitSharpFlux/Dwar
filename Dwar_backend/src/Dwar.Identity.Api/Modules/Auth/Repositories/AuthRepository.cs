using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Modules.Auth.Repositories;

public sealed class AuthRepository(IdentityDbContext db) : IAuthRepository
{
    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) => db.Users.AnyAsync(x => x.Email == email, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct) => WithAccess().SingleOrDefaultAsync(x => x.Email == email, ct);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) => WithAccess().SingleOrDefaultAsync(x => x.Id == id, ct);

    public void Add(User user) => db.Users.Add(user);

    private IQueryable<User> WithAccess() =>
        db
            .Users.Include(x => x.UserRoles.Where(ur => ur.IsActive && ur.Role.IsActive))
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions.Where(rp => rp.IsActive && rp.Permission.IsActive))
                        .ThenInclude(rp => rp.Permission);
}
