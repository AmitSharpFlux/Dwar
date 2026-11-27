using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Dwar.Identity.Api.Modules.Users.Dtos;
using Dwar.Identity.Api.Modules.Users.Repositories;

namespace Dwar.Identity.Api.Modules.Users.Services;

public sealed class UserService(IUserRepository repository, IUnitOfWork unitOfWork) : IUserService
{
    public async Task<PagedResult<UserDto>> SearchAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
        var (items, total) = await repository.SearchAsync(search, page, pageSize, ct);
        return new()
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var x = await repository.GetByIdAsync(id, false, ct);
        return x is null ? null : Map(x);
    }

    public async Task<UserDto?> UpdateAsync(Guid id, UserUpdateDto request, Guid? actorId, CancellationToken ct)
    {
        var x = await repository.GetByIdAsync(id, true, ct);
        if (x is null || request.IsActive is null)
            return null;
        x.IsActive = request.IsActive.Value;
        Audit(x, actorId);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(x);
    }

    public async Task<bool> AssignRoleAsync(Guid id, Guid roleId, Guid? actorId, CancellationToken ct)
    {
        if (await repository.GetByIdAsync(id, true, ct) is null || await repository.GetActiveRoleAsync(roleId, ct) is null)
            return false;
        var link = await repository.GetUserRoleAsync(id, roleId, ct);
        if (link is null)
            repository.AddUserRole(
                new UserRole
                {
                    UserId = id,
                    RoleId = roleId,
                    CreatedBy = actorId,
                }
            );
        else
        {
            link.IsActive = true;
            Audit(link, actorId);
        }
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RemoveRoleAsync(Guid id, Guid roleId, Guid? actorId, CancellationToken ct)
    {
        var link = await repository.GetUserRoleAsync(id, roleId, ct);
        if (link is null || !link.IsActive)
            return false;
        link.IsActive = false;
        Audit(link, actorId);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    private static UserDto Map(User x) =>
        new(
            x.Id,
            x.Email,
            x.IsActive,
            x.UserRoles.Where(y => y.IsActive).Select(y => new UserRoleDto(y.RoleId, y.Role.Name)).ToArray(),
            x.CreatedAt,
            x.UpdatedAt
        );

    private static void Audit(AuditableEntity x, Guid? actorId)
    {
        x.UpdatedAt = DateTimeOffset.UtcNow;
        x.UpdatedBy = actorId;
    }
}
