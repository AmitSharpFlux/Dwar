namespace Dwar.Organization.Api.Modules.Dashboard.Dtos;

public sealed record DashboardSummaryDto(
    Guid OrganizationId,
    string OrganizationName,
    Guid? CommunityId,
    string? CommunityName,
    int ActiveCommunityCount,
    int ActiveMembershipCount
);
