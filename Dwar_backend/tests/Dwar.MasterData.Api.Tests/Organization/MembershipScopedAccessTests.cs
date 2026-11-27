using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Communities.Entities;
using Dwar.Organization.Api.Modules.Communities.Repositories;
using Dwar.Organization.Api.Modules.Memberships.Entities;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Dwar.Organization.Api.Modules.Organizations.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Tests.Organization;

public sealed class MembershipScopedAccessTests
{
    [Fact]
    public async Task SuspendedAndPendingMembershipsCannotAccessTenantData()
    {
        await using var db = Context();
        var active = Status("ACTIVE");
        var suspended = Status("SUSPENDED");
        var pending = Status("PENDING");
        var activeUser = Guid.NewGuid();
        var suspendedUser = Guid.NewGuid();
        var pendingUser = Guid.NewGuid();
        var org = new OrganizationRecord
        {
            Code = "ORG",
            Name = "Org",
            Memberships = [Member(activeUser, active), Member(suspendedUser, suspended), Member(pendingUser, pending)],
        };
        db.Add(org);
        await db.SaveChangesAsync();
        var repository = new OrganizationRepository(db);
        Assert.NotNull(await repository.GetAccessibleAsync(org.Id, activeUser, false, CancellationToken.None));
        Assert.Null(await repository.GetAccessibleAsync(org.Id, suspendedUser, false, CancellationToken.None));
        Assert.Null(await repository.GetAccessibleAsync(org.Id, pendingUser, false, CancellationToken.None));
    }

    [Fact]
    public async Task UserMayBelongToMultipleOrganizationsAndCommunitiesWithDifferentRoles()
    {
        await using var db = Context();
        var active = Status("ACTIVE");
        var user = Guid.NewGuid();
        var org1 = new OrganizationRecord
        {
            Code = "ONE",
            Name = "One",
            Memberships = [Member(user, active, Guid.NewGuid())],
        };
        var org2 = new OrganizationRecord
        {
            Code = "TWO",
            Name = "Two",
            Memberships = [Member(user, active, Guid.NewGuid())],
        };
        var c1 = new Community
        {
            Organization = org1,
            Code = "C1",
            Name = "One",
        };
        var c2 = new Community
        {
            Organization = org2,
            Code = "C2",
            Name = "Two",
        };
        db.AddRange(org1, org2, c1, c2);
        db.CommunityMemberships.AddRange(
            new CommunityMembership
            {
                Community = c1,
                UserId = user,
                RoleId = Guid.NewGuid(),
                Status = active,
            },
            new CommunityMembership
            {
                Community = c2,
                UserId = user,
                RoleId = Guid.NewGuid(),
                Status = active,
            }
        );
        await db.SaveChangesAsync();
        var organizations = await new OrganizationRepository(db).SearchAccessibleAsync(user, null, 1, 20, CancellationToken.None);
        Assert.Equal(2, organizations.TotalCount);
        Assert.Equal(2, await db.CommunityMemberships.CountAsync(x => x.UserId == user));
    }

    [Fact]
    public async Task CommunityAccessIsDeniedWhenOrganizationMembershipIsRevoked()
    {
        await using var db = Context();
        var revoked = Status("REVOKED");
        var user = Guid.NewGuid();
        var org = new OrganizationRecord
        {
            Code = "ORG",
            Name = "Org",
            Memberships = [Member(user, revoked)],
        };
        var community = new Community
        {
            Organization = org,
            Code = "C",
            Name = "Community",
        };
        db.AddRange(org, community);
        await db.SaveChangesAsync();
        Assert.Null(await new CommunityRepository(db).GetAccessibleAsync(community.Id, user, false, CancellationToken.None));
    }

    private static OrganizationMembership Member(Guid user, MembershipStatus status, Guid? role = null) =>
        new()
        {
            UserId = user,
            RoleId = role ?? Guid.NewGuid(),
            Status = status,
        };

    private static MembershipStatus Status(string code) =>
        new()
        {
            Id = code switch
            {
                "PENDING" => Guid.Parse("40000000-0000-0000-0000-000000000001"),
                "ACTIVE" => Guid.Parse("40000000-0000-0000-0000-000000000002"),
                "SUSPENDED" => Guid.Parse("40000000-0000-0000-0000-000000000003"),
                _ => Guid.Parse("40000000-0000-0000-0000-000000000004"),
            },
            Code = code,
            Name = code,
        };

    private static OrganizationDbContext Context() =>
        new(new DbContextOptionsBuilder<OrganizationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
