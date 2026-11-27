namespace Dwar.MasterData.Api.Infrastructure.Persistence;

public sealed class UnitOfWork(MasterDataDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
