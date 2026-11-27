namespace Dwar.Identity.Api.Modules.Roles.Dtos;

public sealed record RoleDto(Guid Id, string Name, bool IsActive, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);
