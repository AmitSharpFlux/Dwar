namespace Dwar.Identity.Api.Modules.Roles.Dtos;

public sealed record RoleDetailDto(
    Guid Id,
    string Name,
    bool IsActive,
    IReadOnlyCollection<RolePermissionDto> Permissions,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
