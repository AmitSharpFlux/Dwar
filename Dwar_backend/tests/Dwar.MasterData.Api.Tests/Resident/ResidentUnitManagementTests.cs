using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Buildings.Repositories;
using Dwar.Resident.Api.Modules.Residents.Dtos;
using Dwar.Resident.Api.Modules.Residents.Repositories;
using Dwar.Resident.Api.Modules.Residents.Services;
using Dwar.Resident.Api.Modules.Units.Dtos;
using Dwar.Resident.Api.Modules.Units.Repositories;
using Dwar.Resident.Api.Modules.Units.Services;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests.Resident;

public sealed class ResidentUnitManagementTests
{
    private static readonly Guid ResidentType = Guid.Parse("51000000-0000-0000-0000-000000000031"),
        Occupancy = Guid.Parse("51000000-0000-0000-0000-000000000022"),
        UnitType = Guid.Parse("51000000-0000-0000-0000-000000000011"),
        Relationship = Guid.Parse("51000000-0000-0000-0000-000000000051");

    [Fact]
    public async Task CrossCommunityScopeIsRejected()
    {
        await using var db = Context();
        var external = External(false);
        var service = Residents(db, external);
        var result = await service.CreateAsync(Request(), Guid.NewGuid(), CancellationToken.None);
        Assert.Null(result);
        Assert.Empty(db.Residents);
        Assert.Empty(db.IntegrationOutbox);
    }

    [Fact]
    public async Task WorkflowRejectResubmitApproveIsExplicitAndAudited()
    {
        await using var db = Context();
        var service = Residents(db, External(true));
        var resident = await service.CreateAsync(Request(), Guid.NewGuid(), CancellationToken.None);
        Assert.NotNull(resident);
        Assert.True(
            await service.TransitionAsync(
                resident!.Id,
                resident.OrganizationId,
                resident.CommunityId,
                "REJECT",
                "Incomplete",
                Guid.NewGuid(),
                CancellationToken.None
            )
        );
        Assert.False(
            await service.TransitionAsync(
                resident.Id,
                resident.OrganizationId,
                resident.CommunityId,
                "APPROVE",
                null,
                Guid.NewGuid(),
                CancellationToken.None
            )
        );
        Assert.True(
            await service.TransitionAsync(
                resident.Id,
                resident.OrganizationId,
                resident.CommunityId,
                "RESUBMIT",
                null,
                Guid.NewGuid(),
                CancellationToken.None
            )
        );
        Assert.True(
            await service.TransitionAsync(
                resident.Id,
                resident.OrganizationId,
                resident.CommunityId,
                "APPROVE",
                null,
                Guid.NewGuid(),
                CancellationToken.None
            )
        );
        Assert.Equal("APPROVED", (await db.ResidentCommunityScopes.SingleAsync()).ApprovalStatusCode);
        Assert.Equal(4, await db.ResidentAuditEvents.CountAsync());
        Assert.Equal(4, await db.IntegrationOutbox.CountAsync());
    }

    [Fact]
    public async Task StandaloneUnitAssignmentIsSoftRemovedAndHistoryPreserved()
    {
        await using var db = Context();
        var external = External(true);
        var unitService = new UnitService(new UnitRepository(db), new BuildingRepository(db), external, new UnitOfWork(db));
        var request = Request();
        var unit = await unitService.CreateAsync(
            new UnitRequest
            {
                OrganizationId = request.OrganizationId,
                CommunityId = request.CommunityId,
                UnitNumber = "A-101",
                UnitTypeId = UnitType,
                OccupancyStatusId = Occupancy,
            },
            Guid.NewGuid(),
            CancellationToken.None
        );
        var service = Residents(db, external);
        var resident = await service.CreateAsync(request, Guid.NewGuid(), CancellationToken.None);
        await service.TransitionAsync(
            resident!.Id,
            request.OrganizationId!.Value,
            request.CommunityId!.Value,
            "APPROVE",
            null,
            Guid.NewGuid(),
            CancellationToken.None
        );
        var assignment = await service.AssignAsync(
            resident.Id,
            request.OrganizationId.Value,
            request.CommunityId.Value,
            new AssignmentRequest
            {
                UnitId = unit!.Id,
                RelationshipTypeId = Relationship,
                StartDate = DateOnly.FromDateTime(DateTime.Today),
            },
            Guid.NewGuid(),
            CancellationToken.None
        );
        Assert.NotNull(assignment);
        Assert.Null(
            await service.AssignAsync(
                resident.Id,
                request.OrganizationId.Value,
                request.CommunityId.Value,
                new AssignmentRequest
                {
                    UnitId = unit.Id,
                    RelationshipTypeId = Relationship,
                    StartDate = DateOnly.FromDateTime(DateTime.Today),
                },
                Guid.NewGuid(),
                CancellationToken.None
            )
        );
        Assert.True(
            await service.RemoveAssignmentAsync(
                resident.Id,
                assignment!.Id,
                request.OrganizationId.Value,
                request.CommunityId.Value,
                Guid.NewGuid(),
                CancellationToken.None
            )
        );
        var stored = await db.ResidentUnitAssignments.SingleAsync();
        Assert.False(stored.IsActive);
        Assert.NotNull(stored.EndDate);
    }

    [Fact]
    public async Task ContactInformationCanBeMasked()
    {
        await using var db = Context();
        var service = Residents(db, External(true));
        var resident = await service.CreateAsync(Request(), Guid.NewGuid(), CancellationToken.None);
        var masked = await service.GetAsync(resident!.Id, resident.OrganizationId, resident.CommunityId, false, CancellationToken.None);
        Assert.Null(masked!.Email);
        Assert.Null(masked.Phone);
    }

    private static ResidentService Residents(ResidentDbContext db, IExternalDirectory external) =>
        new(new ResidentRepository(db), new UnitRepository(db), external, new UnitOfWork(db));

    private static ResidentCreateRequest Request() =>
        new()
        {
            OrganizationId = Guid.NewGuid(),
            CommunityId = Guid.NewGuid(),
            FirstName = "Rahul",
            LastName = "Sharma",
            Email = "rahul@example.com",
            Phone = "+919876543210",
            ResidentTypeId = ResidentType,
        };

    private static IExternalDirectory External(bool scope)
    {
        var x = Substitute.For<IExternalDirectory>();
        x.OrganizationAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(scope);
        x.CommunityAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(scope);
        x.LookupValueExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        x.UserExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        return x;
    }

    private static ResidentDbContext Context() =>
        new(new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
