using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Departments.Entities;
using Dwar.MasterData.Api.Modules.Departments.Repositories;
using Dwar.MasterData.Api.Modules.Departments.Services;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests;

public sealed class InactiveRecordsTests
{
    [Fact]
    public async Task Department_Reactivate_RestoresInactiveRecord()
    {
        var repository = Substitute.For<IDepartmentRepository>();
        var unit = Substitute.For<IUnitOfWork>();
        var service = new DepartmentService(repository, unit);
        var entity = new Department
        {
            Code = "OPS",
            Name = "Operations",
            IsActive = false,
        };
        repository.GetAnyByIdAsync(entity.Id, Arg.Any<CancellationToken>()).Returns(entity);

        Assert.True(await service.ReactivateAsync(entity.Id, Guid.NewGuid(), CancellationToken.None));
        Assert.True(entity.IsActive);
        Assert.NotNull(entity.UpdatedAt);
        await unit.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Department_Reactivate_UnknownIdReturnsFalse()
    {
        var repository = Substitute.For<IDepartmentRepository>();
        var service = new DepartmentService(repository, Substitute.For<IUnitOfWork>());
        Assert.False(await service.ReactivateAsync(Guid.NewGuid(), null, CancellationToken.None));
    }

    [Fact]
    public async Task Department_List_UsesIncludeInactiveOnlyWhenRequested()
    {
        var repository = Substitute.For<IDepartmentRepository>();
        repository
            .GetPagedActiveAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((Array.Empty<Department>(), 0));
        repository
            .GetPagedAsync(Arg.Any<string?>(), true, Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(
                (
                    new[]
                    {
                        new Department
                        {
                            Code = "OLD",
                            Name = "Old",
                            IsActive = false,
                        },
                    },
                    1
                )
            );
        var service = new DepartmentService(repository, Substitute.For<IUnitOfWork>());

        var active = await service.GetPagedAsync(null, 1, 20, CancellationToken.None);
        var all = await service.GetPagedAsync(null, 1, 20, CancellationToken.None, includeInactive: true);

        Assert.Empty(active.Items);
        Assert.Single(all.Items);
        Assert.False(all.Items.Single().IsActive);
    }
}
