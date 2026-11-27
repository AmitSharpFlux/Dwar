namespace Dwar.MasterData.Api.Modules.Departments.Dtos;

public sealed record DepartmentDto(
    Guid Id,
    string Code,
    string Name,
    int SortOrder,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
