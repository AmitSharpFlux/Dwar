namespace Dwar.Identity.Api.Modules.Users.Dtos;

public sealed record UserDto(
    Guid Id,
    string Email,
    bool IsActive,
    IReadOnlyCollection<UserRoleDto> Roles,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
