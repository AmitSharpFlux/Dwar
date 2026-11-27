using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Communities.Dtos;
using Dwar.Organization.Api.Modules.Communities.Entities;
using Dwar.Organization.Api.Modules.Communities.Repositories;
using Dwar.Organization.Api.Modules.Communities.Services;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Tests.Organization;

public sealed class CommunityIsolationTests
{
    [Fact]
    public async Task UserCannotReadOrMutateCommunityOutsideMembership()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        await using var db = Context();
        var oa = new OrganizationRecord
        {
            Code = "A",
            Name = "A",
            Memberships = [new OrganizationMembership { UserId = a }],
        };
        var ob = new OrganizationRecord
        {
            Code = "B",
            Name = "B",
            Memberships = [new OrganizationMembership { UserId = b }],
        };
        var cb = new Community
        {
            Organization = ob,
            Code = "B1",
            Name = "B Community",
        };
        db.AddRange(oa, ob, cb);
        await db.SaveChangesAsync();
        var service = new CommunityService(new CommunityRepository(db), new UnitOfWork(db));
        Assert.Null(await service.GetAsync(cb.Id, a, CancellationToken.None));
        Assert.Null(
            await service.UpdateAsync(
                cb.Id,
                new CommunityUpdateDto
                {
                    OrganizationId = ob.Id,
                    Code = "HACK",
                    Name = "Changed",
                },
                a,
                CancellationToken.None
            )
        );
        Assert.False(await service.DeactivateAsync(cb.Id, a, CancellationToken.None));
        Assert.Null(
            await service.CreateAsync(
                new CommunityCreateDto
                {
                    OrganizationId = ob.Id,
                    Code = "X",
                    Name = "X",
                },
                a,
                CancellationToken.None
            )
        );
    }

    [Fact]
    public async Task CommunityCodeIsScopedToOrganizationAndStandaloneCommunityIsValid()
    {
        var user = Guid.NewGuid();
        await using var db = Context();
        var one = new OrganizationRecord
        {
            Code = "ONE",
            Name = "One",
            Memberships = [new OrganizationMembership { UserId = user }],
        };
        var two = new OrganizationRecord
        {
            Code = "TWO",
            Name = "Two",
            Memberships = [new OrganizationMembership { UserId = user }],
        };
        db.AddRange(one, two);
        await db.SaveChangesAsync();
        var service = new CommunityService(new CommunityRepository(db), new UnitOfWork(db));
        var first = await service.CreateAsync(
            new CommunityCreateDto
            {
                OrganizationId = one.Id,
                Code = "MAIN",
                Name = "Standalone Property",
            },
            user,
            CancellationToken.None
        );
        var duplicate = await service.CreateAsync(
            new CommunityCreateDto
            {
                OrganizationId = one.Id,
                Code = "MAIN",
                Name = "Duplicate",
            },
            user,
            CancellationToken.None
        );
        var other = await service.CreateAsync(
            new CommunityCreateDto
            {
                OrganizationId = two.Id,
                Code = "MAIN",
                Name = "Other",
            },
            user,
            CancellationToken.None
        );
        Assert.NotNull(first);
        Assert.Null(duplicate);
        Assert.NotNull(other);
    }

    [Fact]
    public async Task SearchReturnsOnlyActiveCommunitiesInAccessibleOrganizations()
    {
        var user = Guid.NewGuid();
        await using var db = Context();
        var org = new OrganizationRecord
        {
            Code = "ORG",
            Name = "Org",
            Memberships = [new OrganizationMembership { UserId = user }],
        };
        db.AddRange(
            new Community
            {
                Organization = org,
                Code = "ACTIVE",
                Name = "Active",
            },
            new Community
            {
                Organization = org,
                Code = "INACTIVE",
                Name = "Inactive",
                IsActive = false,
            }
        );
        await db.SaveChangesAsync();
        var result = await new CommunityService(new CommunityRepository(db), new UnitOfWork(db)).SearchAsync(
            user,
            org.Id,
            null,
            1,
            20,
            CancellationToken.None
        );
        Assert.Equal("ACTIVE", Assert.Single(result.Items).Code);
    }

    private static OrganizationDbContext Context() =>
        new(new DbContextOptionsBuilder<OrganizationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
