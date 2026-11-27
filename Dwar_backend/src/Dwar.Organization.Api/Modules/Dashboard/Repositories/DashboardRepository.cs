using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Dashboard.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Modules.Dashboard.Repositories;

public sealed class DashboardRepository(OrganizationDbContext db) : IDashboardRepository
{
    private static readonly Guid Active = Guid.Parse("40000000-0000-0000-0000-000000000002");

    public async Task<DashboardSummaryDto?> GetSummaryAsync(Guid organizationId, Guid? communityId, Guid userId, CancellationToken ct)
    {
        var organization = await db
            .Organizations.AsNoTracking()
            .Where(x =>
                x.Id == organizationId && x.IsActive && x.Memberships.Any(m => m.UserId == userId && m.IsActive && m.StatusId == Active)
            )
            .Select(x => new { x.Id, x.Name })
            .SingleOrDefaultAsync(ct);
        if (organization is null)
            return null;
        string? communityName = null;
        if (communityId.HasValue)
        {
            communityName = await db
                .Communities.AsNoTracking()
                .Where(x => x.Id == communityId && x.OrganizationId == organizationId && x.IsActive)
                .Select(x => x.Name)
                .SingleOrDefaultAsync(ct);
            if (communityName is null)
                return null;
        }
        var communityCount = await db.Communities.CountAsync(x => x.OrganizationId == organizationId && x.IsActive, ct);
        var memberCount = await db.OrganizationMemberships.CountAsync(
            x => x.OrganizationId == organizationId && x.IsActive && x.StatusId == Active,
            ct
        );
        return new(organization.Id, organization.Name, communityId, communityName, communityCount, memberCount);
    }
}
