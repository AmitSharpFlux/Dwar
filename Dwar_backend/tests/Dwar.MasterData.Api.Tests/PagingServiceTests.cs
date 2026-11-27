using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Departments.Entities;
using Dwar.MasterData.Api.Modules.Departments.Repositories;
using Dwar.MasterData.Api.Modules.Departments.Services;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;
using Dwar.MasterData.Api.Modules.LookupManagement.Services;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests;

public sealed class PagingServiceTests
{
    [Fact]
    public async Task DepartmentPaging_ForwardsSearchAndCapsPageSize()
    {
        var repository = Substitute.For<IDepartmentRepository>();
        repository.GetPagedActiveAsync("ops", 1, 100, Arg.Any<CancellationToken>()).Returns((Array.Empty<Department>(), 0));
        var service = new DepartmentService(repository, Substitute.For<IUnitOfWork>());

        var result = await service.GetPagedAsync("ops", 0, 500, CancellationToken.None);

        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        Assert.Equal(0, result.TotalCount);
        await repository.Received(1).GetPagedActiveAsync("ops", 1, 100, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LookupTypePaging_ForwardsSearchAndCapsPageSize()
    {
        var repository = Substitute.For<ILookupTypeRepository>();
        repository.GetPagedActiveAsync("status", 1, 100, Arg.Any<CancellationToken>()).Returns((Array.Empty<LookupType>(), 0));
        var service = new LookupTypeService(repository, Substitute.For<IUnitOfWork>());

        var result = await service.GetPagedAsync("status", -1, 101, CancellationToken.None);

        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        await repository.Received(1).GetPagedActiveAsync("status", 1, 100, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LookupValuePaging_ForwardsScopeAndSearchAndCapsPageSize()
    {
        var lookupTypeId = Guid.NewGuid();
        var repository = Substitute.For<ILookupValueRepository>();
        repository
            .GetPagedActiveAsync(lookupTypeId, "pending", 1, 100, Arg.Any<CancellationToken>())
            .Returns((Array.Empty<LookupValue>(), 0));
        var service = new LookupValueService(repository, Substitute.For<ILookupTypeRepository>(), Substitute.For<IUnitOfWork>());

        var result = await service.GetPagedAsync(lookupTypeId, "pending", 0, int.MaxValue, CancellationToken.None);

        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        Assert.Empty(result.Items);
        await repository.Received(1).GetPagedActiveAsync(lookupTypeId, "pending", 1, 100, Arg.Any<CancellationToken>());
    }
}
