namespace Dwar.Resident.Api.Infrastructure.Persistence;

public sealed class UnitOfWork(ResidentDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
