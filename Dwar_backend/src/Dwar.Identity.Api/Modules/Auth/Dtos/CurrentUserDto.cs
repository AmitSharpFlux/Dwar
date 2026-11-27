namespace Dwar.Identity.Api.Modules.Auth.Dtos;

public sealed record CurrentUserDto(Guid Id, string Email, IReadOnlyCollection<string> Roles, IReadOnlyCollection<string> Permissions);
