namespace Dwar.Organization.Api.Modules.Communities.Dtos;

public sealed record CommunityDto(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
