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

/// <summary>
/// The EF in-memory provider ignores HasMaxLength, so a value that PostgreSQL would reject (e.g. the
/// 105-character idempotency key that broke resident registration with HTTP 500) passes silently.
/// These tests run the full resident workflow and then check every persisted string against the
/// column length configured in the model.
/// </summary>
public sealed class ResidentColumnLimitTests
{
    [Fact]
    public async Task FullResidentWorkflow_PersistsOnlyValuesThatFitTheirColumns()
    {
        await using var db = new ResidentDbContext(
            new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        );
        var external = Substitute.For<IExternalDirectory>();
        external.OrganizationAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        external.CommunityAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        external.LookupValueExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        external.UserExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        var o = Guid.NewGuid();
        var c = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var ct = CancellationToken.None;

        var units = new UnitService(new UnitRepository(db), new BuildingRepository(db), external, new UnitOfWork(db));
        var unit = await units.CreateAsync(
            new UnitRequest
            {
                OrganizationId = o,
                CommunityId = c,
                UnitNumber = "A-101",
                UnitTypeId = Guid.NewGuid(),
                OccupancyStatusId = Guid.NewGuid(),
            },
            actor,
            ct
        );
        var residents = new ResidentService(new ResidentRepository(db), new UnitRepository(db), external, new UnitOfWork(db));
        var resident = await residents.CreateAsync(
            new ResidentCreateRequest
            {
                OrganizationId = o,
                CommunityId = c,
                FirstName = "Rahul",
                LastName = "Sharma",
                Email = "rahul@example.com",
                Phone = "+919876543210",
                ResidentTypeId = Guid.NewGuid(),
            },
            actor,
            ct
        );
        Assert.NotNull(resident);
        Assert.True(await residents.TransitionAsync(resident!.Id, o, c, "REJECT", "Incomplete", actor, ct));
        Assert.True(await residents.TransitionAsync(resident.Id, o, c, "RESUBMIT", null, actor, ct));
        Assert.True(await residents.TransitionAsync(resident.Id, o, c, "APPROVE", null, actor, ct));
        var assignment = await residents.AssignAsync(
            resident.Id,
            o,
            c,
            new AssignmentRequest
            {
                UnitId = unit!.Id,
                RelationshipTypeId = Guid.NewGuid(),
                StartDate = DateOnly.FromDateTime(DateTime.Today),
            },
            actor,
            ct
        );
        Assert.NotNull(assignment);
        Assert.True(await residents.RemoveAssignmentAsync(resident.Id, assignment!.Id, o, c, actor, ct));
        Assert.True(await residents.TransitionAsync(resident.Id, o, c, "DEACTIVATE", null, actor, ct));
        Assert.True(await residents.TransitionAsync(resident.Id, o, c, "REACTIVATE", null, actor, ct));

        Assert.NotEmpty(db.IntegrationOutbox);
        var violations = new List<string>();
        foreach (var entityType in db.Model.GetEntityTypes())
        {
            var limited = entityType.GetProperties().Where(p => p.ClrType == typeof(string) && p.GetMaxLength() is not null).ToArray();
            if (limited.Length == 0)
                continue;
            var rows =
                (IEnumerable<object>)
                    typeof(DbContext)
                        .GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!
                        .MakeGenericMethod(entityType.ClrType)
                        .Invoke(db, null)!;
            foreach (var row in rows)
            foreach (var property in limited)
                if (property.PropertyInfo?.GetValue(row) is string value && value.Length > property.GetMaxLength())
                    violations.Add(
                        $"{entityType.GetTableName()}.{property.GetColumnName()} = {value.Length} chars > {property.GetMaxLength()}: '{value}'"
                    );
        }
        Assert.Empty(violations);
    }

    [Fact]
    public void IdempotencyKey_ForLongestEventCode_FitsTheColumn()
    {
        using var db = new ResidentDbContext(
            new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
        );
        var max = db.Model.GetEntityTypes().SelectMany(e => e.GetProperties()).Single(p => p.Name == "IdempotencyKey").GetMaxLength();
        var key = $"resident.registration.submitted:{Guid.NewGuid():N}:{Guid.NewGuid():N}";
        Assert.True(key.Length <= max, $"{key.Length} > {max}");
    }
}
