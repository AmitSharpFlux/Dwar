using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Organizations.Dtos;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Dwar.Organization.Api.Modules.Organizations.Repositories;
using Dwar.Organization.Api.Modules.Organizations.Services;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Tests.Organization;

public sealed class OrganizationIsolationTests
{
    [Fact]
    public async Task UserA_CannotRetrieveOrMutateOrganizationB_ByChangingId()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        await using var db = CreateContext();
        var organizationA = new OrganizationRecord
        {
            Code = "A",
            Name = "Organization A",
            Memberships = [new OrganizationMembership { UserId = userA }],
        };
        var organizationB = new OrganizationRecord
        {
            Code = "B",
            Name = "Organization B",
            Memberships = [new OrganizationMembership { UserId = userB }],
        };
        db.AddRange(organizationA, organizationB);
        await db.SaveChangesAsync();
        var service = new OrganizationService(new OrganizationRepository(db), new UnitOfWork(db));

        Assert.NotNull(await service.GetAsync(organizationA.Id, userA, CancellationToken.None));
        Assert.Null(await service.GetAsync(organizationB.Id, userA, CancellationToken.None));
        Assert.Null(
            await service.UpdateAsync(
                organizationB.Id,
                new OrganizationUpdateDto { Code = "HACK", Name = "Changed" },
                userA,
                CancellationToken.None
            )
        );
        Assert.False(await service.DeactivateAsync(organizationB.Id, userA, CancellationToken.None));
        Assert.True((await db.Organizations.SingleAsync(x => x.Id == organizationB.Id)).IsActive);
    }

    [Fact]
    public async Task Create_AutomaticallyCreatesCreatorMembership()
    {
        var creator = Guid.NewGuid();
        await using var db = CreateContext();
        var service = new OrganizationService(new OrganizationRepository(db), new UnitOfWork(db));
        var result = await service.CreateAsync(
            new OrganizationCreateDto { Code = " acme ", Name = " Acme " },
            creator,
            CancellationToken.None
        );
        Assert.Equal("ACME", result?.Code);
        Assert.True(await db.OrganizationMemberships.AnyAsync(x => x.OrganizationId == result!.Id && x.UserId == creator && x.IsActive));
    }

    [Fact]
    public async Task List_ReturnsOnlyActiveOrganizationsWithActiveMembership()
    {
        var user = Guid.NewGuid();
        await using var db = CreateContext();
        db.Organizations.AddRange(
            new OrganizationRecord
            {
                Code = "VISIBLE",
                Name = "Visible",
                Memberships = [new OrganizationMembership { UserId = user }],
            },
            new OrganizationRecord
            {
                Code = "INACTIVE_MEMBER",
                Name = "Hidden membership",
                Memberships = [new OrganizationMembership { UserId = user, IsActive = false }],
            },
            new OrganizationRecord
            {
                Code = "OTHER",
                Name = "Other user",
                Memberships = [new OrganizationMembership { UserId = Guid.NewGuid() }],
            }
        );
        await db.SaveChangesAsync();
        var result = await new OrganizationService(new OrganizationRepository(db), new UnitOfWork(db)).SearchAsync(
            user,
            null,
            1,
            20,
            CancellationToken.None
        );
        Assert.Equal("VISIBLE", Assert.Single(result.Items).Code);
    }

    private static OrganizationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<OrganizationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
