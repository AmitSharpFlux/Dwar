using Dwar.Identity.Api.Modules.Auth.Entities;

namespace Dwar.Identity.Api.Modules.Auth.Repositories;

public interface IAuthRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken ct);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
    void Add(User user);
}
