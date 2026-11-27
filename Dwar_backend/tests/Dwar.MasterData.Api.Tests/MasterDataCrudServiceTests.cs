using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Departments.Dtos;
using Dwar.MasterData.Api.Modules.Departments.Entities;
using Dwar.MasterData.Api.Modules.Departments.Repositories;
using Dwar.MasterData.Api.Modules.Departments.Services;
using Dwar.MasterData.Api.Modules.LookupManagement.Dtos;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;
using Dwar.MasterData.Api.Modules.LookupManagement.Services;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests;

public sealed class MasterDataCrudServiceTests
{
    [Fact]
    public async Task Department_CreateNormalizesCode_AndDeactivateIsSoft()
    {
        var repository = Substitute.For<IDepartmentRepository>();
        var unit = Substitute.For<IUnitOfWork>();
        var service = new DepartmentService(repository, unit);
        var created = await service.CreateAsync(
            new DepartmentCreateDto
            {
                Code = " ops ",
                Name = " Operations ",
                SortOrder = 2,
            },
            null,
            CancellationToken.None
        );
        Assert.Equal("OPS", created?.Code);
        repository.Received(1).Add(Arg.Is<Department>(x => x.Code == "OPS" && x.Name == "Operations"));
        var entity = new Department { Code = "OPS", Name = "Operations" };
        repository.GetActiveByIdAsync(entity.Id, Arg.Any<CancellationToken>()).Returns(entity);
        Assert.True(await service.DeactivateAsync(entity.Id, null, CancellationToken.None));
        Assert.False(entity.IsActive);
    }

    [Fact]
    public async Task LookupType_CreateUpdateAndDeactivate_UsesSoftState()
    {
        var repository = Substitute.For<ILookupTypeRepository>();
        var service = new LookupTypeService(repository, Substitute.For<IUnitOfWork>());
        var created = await service.CreateAsync(
            new LookupTypeCreateDto { Code = " priority ", Name = " Priority " },
            null,
            CancellationToken.None
        );
        Assert.Equal("PRIORITY", created?.Code);
        var entity = new LookupType { Code = "PRIORITY", Name = "Priority" };
        repository.GetActiveByIdAsync(entity.Id, Arg.Any<CancellationToken>()).Returns(entity);
        var updated = await service.UpdateAsync(
            entity.Id,
            new LookupTypeUpdateDto { Code = "priority", Name = "Work priority" },
            null,
            CancellationToken.None
        );
        Assert.Equal("Work priority", updated?.Name);
        Assert.True(await service.DeactivateAsync(entity.Id, null, CancellationToken.None));
        Assert.False(entity.IsActive);
    }

    [Fact]
    public async Task LookupValue_RequiresActiveType_AndSoftDeactivates()
    {
        var typeId = Guid.NewGuid();
        var repository = Substitute.For<ILookupValueRepository>();
        var types = Substitute.For<ILookupTypeRepository>();
        types.ActiveExistsAsync(typeId, Arg.Any<CancellationToken>()).Returns(true);
        var service = new LookupValueService(repository, types, Substitute.For<IUnitOfWork>());
        var created = await service.CreateAsync(
            new LookupValueCreateDto
            {
                LookupTypeId = typeId,
                Code = " high ",
                Label = " High ",
                SortOrder = 3,
            },
            null,
            CancellationToken.None
        );
        Assert.Equal("HIGH", created?.Code);
        repository.Received(1).Add(Arg.Is<LookupValue>(x => x.Label == "High"));
        var entity = new LookupValue
        {
            LookupTypeId = typeId,
            Code = "HIGH",
            Label = "High",
        };
        repository.GetActiveByIdAsync(entity.Id, Arg.Any<CancellationToken>()).Returns(entity);
        Assert.True(await service.DeactivateAsync(entity.Id, null, CancellationToken.None));
        Assert.False(entity.IsActive);
    }

    [Fact]
    public async Task LookupValue_CreateRejectsInactiveLookupType()
    {
        var repository = Substitute.For<ILookupValueRepository>();
        var types = Substitute.For<ILookupTypeRepository>();
        var service = new LookupValueService(repository, types, Substitute.For<IUnitOfWork>());
        var result = await service.CreateAsync(
            new LookupValueCreateDto
            {
                LookupTypeId = Guid.NewGuid(),
                Code = "X",
                Label = "X",
            },
            null,
            CancellationToken.None
        );
        Assert.Null(result);
        repository.DidNotReceiveWithAnyArgs().Add(default!);
    }
}
