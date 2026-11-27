namespace Dwar.Identity.Api.Modules.Auth.Dtos;

public sealed record LoginResponseDto(string Token, DateTimeOffset ExpiresAt);
