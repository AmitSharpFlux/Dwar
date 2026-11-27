namespace Dwar.Organization.Api.Modules.Organizations.Dtos;

public sealed record OrganizationDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
