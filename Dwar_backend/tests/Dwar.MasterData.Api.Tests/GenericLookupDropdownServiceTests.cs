using Dwar.MasterData.Api.Modules.Dropdowns.Services;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests;

public sealed class GenericLookupDropdownServiceTests
{
    [Theory]
    [InlineData("priority", "PRIORITY")]
    [InlineData("order-status", "ORDER_STATUS")]
    [InlineData("order_status", "ORDER_STATUS")]
    [InlineData(" Order  Status ", "ORDER_STATUS")]
    [InlineData("invalid/key", null)]
    public void NormalizeKey_ProducesStableSafeLookupCode(string key, string? expected) =>
        Assert.Equal(expected, GenericLookupDropdownService.NormalizeKey(key));

    [Fact]
    public async Task GetItems_ResolvesActiveTypeAndReturnsPagedActiveValues()
    {
        var typeId = Guid.NewGuid();
        var lookupTypeRepository = Substitute.For<ILookupTypeRepository>();
        var lookupValueRepository = Substitute.For<ILookupValueRepository>();
        lookupTypeRepository
            .GetActiveByCodeAsync("PRIORITY", Arg.Any<CancellationToken>())
            .Returns(
                new LookupType
                {
                    Id = typeId,
                    Code = "PRIORITY",
                    Name = "Priority",
                }
            );
        lookupValueRepository
            .GetPagedActiveAsync(typeId, "hi", 2, 2, Arg.Any<CancellationToken>())
            .Returns(
                (
                    new[]
                    {
                        new LookupValue
                        {
                            Id = Guid.NewGuid(),
                            LookupTypeId = typeId,
                            Code = "HIGH",
                            Label = "High",
                        },
                    },
                    3
                )
            );
        var service = new GenericLookupDropdownService(lookupTypeRepository, lookupValueRepository);

        var result = await service.GetItemsAsync("priority", "hi", 2, 2, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal("High", Assert.Single(result.Items).Label);
        await lookupValueRepository.Received(1).GetPagedActiveAsync(typeId, "hi", 2, 2, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetItems_ReturnsNullForUnknownOrInactiveType()
    {
        var lookupTypeRepository = Substitute.For<ILookupTypeRepository>();
        var lookupValueRepository = Substitute.For<ILookupValueRepository>();
        lookupTypeRepository.GetActiveByCodeAsync("UNKNOWN", Arg.Any<CancellationToken>()).Returns((LookupType?)null);
        var service = new GenericLookupDropdownService(lookupTypeRepository, lookupValueRepository);

        var result = await service.GetItemsAsync("unknown", null, 1, 20, CancellationToken.None);

        Assert.Null(result);
        await lookupValueRepository.DidNotReceiveWithAnyArgs().GetPagedActiveAsync(default, default, default, default, default);
    }
}
