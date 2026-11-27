namespace Dwar.Identity.Api.Modules.Permissions.Dtos;

public sealed record PermissionDto(Guid Id, string Code, string Name, bool IsActive);
