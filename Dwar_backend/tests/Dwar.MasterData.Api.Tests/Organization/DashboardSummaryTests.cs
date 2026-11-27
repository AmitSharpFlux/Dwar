using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Communities.Entities;
using Dwar.Organization.Api.Modules.Dashboard.Repositories;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Tests.Organization;

public sealed class DashboardSummaryTests
{
    private static readonly Guid Active = Guid.Parse("40000000-0000-0000-0000-000000000002");

    [Fact]
    public async Task SummaryReturnsOnlyAccessibleTenantData()
    {
        var user = Guid.NewGuid();
        await using var db = Context();
        var org = new OrganizationRecord
        {
            Code = "ORG",
            Name = "Organization",
            Memberships =
            [
                new OrganizationMembership
                {
                    UserId = user,
                    RoleId = Guid.NewGuid(),
                    StatusId = Active,
                },
                new OrganizationMembership
                {
                    UserId = Guid.NewGuid(),
                    RoleId = Guid.NewGuid(),
                    StatusId = Active,
                },
            ],
        };
        db.AddRange(
            new Community
            {
                Organization = org,
                Code = "ONE",
                Name = "One",
            },
            new Community
            {
                Organization = org,
                Code = "OFF",
                Name = "Off",
                IsActive = false,
            }
        );
        await db.SaveChangesAsync();
        var summary = await new DashboardRepository(db).GetSummaryAsync(org.Id, null, user, CancellationToken.None);
        Assert.NotNull(summary);
        Assert.Equal(1, summary.ActiveCommunityCount);
        Assert.Equal(2, summary.ActiveMembershipCount);
        Assert.Null(await new DashboardRepository(db).GetSummaryAsync(org.Id, null, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task CommunityContextMustBelongToSelectedOrganization()
    {
        var user = Guid.NewGuid();
        await using var db = Context();
        var one = new OrganizationRecord
        {
            Code = "ONE",
            Name = "One",
            Memberships =
            [
                new OrganizationMembership
                {
                    UserId = user,
                    RoleId = Guid.NewGuid(),
                    StatusId = Active,
                },
            ],
        };
        var two = new OrganizationRecord { Code = "TWO", Name = "Two" };
        var foreign = new Community
        {
            Organization = two,
            Code = "F",
            Name = "Foreign",
        };
        db.AddRange(one, two, foreign);
        await db.SaveChangesAsync();
        Assert.Null(await new DashboardRepository(db).GetSummaryAsync(one.Id, foreign.Id, user, CancellationToken.None));
    }

    private static OrganizationDbContext Context() =>
        new(new DbContextOptionsBuilder<OrganizationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
