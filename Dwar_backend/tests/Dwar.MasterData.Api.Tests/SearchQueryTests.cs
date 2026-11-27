using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Departments.Repositories;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Dwar.MasterData.Api.Tests;

public sealed class SearchQueryTests
{
    private static MasterDataDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MasterDataDbContext>()
            .UseNpgsql("Host=localhost;Database=query_generation_only;Username=test;Password=test")
            .Options;
        return new MasterDataDbContext(options);
    }

    [Fact]
    public void DepartmentSearch_UsesPostgresIlikeForCodeAndName()
    {
        using var context = CreateContext();
        var sql = new DepartmentRepository(context).BuildActiveQuery("ops").ToQueryString();

        Assert.Contains("ILIKE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("d.code", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("d.name", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("is_active", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LookupTypeSearch_UsesPostgresIlikeForCodeAndName()
    {
        using var context = CreateContext();
        var sql = new LookupTypeRepository(context).BuildActiveQuery("status").ToQueryString();

        Assert.Contains("ILIKE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("l.code", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("l.name", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("is_active", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LookupValueSearch_UsesPostgresIlikeWithinLookupType()
    {
        using var context = CreateContext();
        var sql = new LookupValueRepository(context).BuildActiveQuery(Guid.NewGuid(), "pending").ToQueryString();

        Assert.Contains("ILIKE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("l.code", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("l.label", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("lookup_type_id", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("is_active", sql, StringComparison.OrdinalIgnoreCase);
    }
}
