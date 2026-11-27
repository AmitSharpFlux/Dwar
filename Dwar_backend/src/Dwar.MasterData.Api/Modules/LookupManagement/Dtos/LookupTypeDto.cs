namespace Dwar.MasterData.Api.Modules.LookupManagement.Dtos;

public sealed record LookupTypeDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
