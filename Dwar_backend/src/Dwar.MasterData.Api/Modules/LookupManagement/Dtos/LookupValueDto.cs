namespace Dwar.MasterData.Api.Modules.LookupManagement.Dtos;

public sealed record LookupValueDto(
    Guid Id,
    Guid LookupTypeId,
    string Code,
    string Label,
    int SortOrder,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
