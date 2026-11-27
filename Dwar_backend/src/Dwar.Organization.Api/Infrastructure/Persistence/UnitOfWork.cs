namespace Dwar.Organization.Api.Infrastructure.Persistence;

public sealed class UnitOfWork(OrganizationDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);
}
