using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Units.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Units.Repositories;

public sealed class UnitRepository(ResidentDbContext db) : IUnitRepository
{
    public async Task<(IReadOnlyCollection<ResidentialUnit>, int)> SearchAsync(
        Guid o,
        Guid c,
        Guid? b,
        string? s,
        int p,
        int ps,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        var q = db.Units.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && (includeInactive || x.IsActive));
        if (b.HasValue)
            q = q.Where(x => x.BuildingId == b);
        if (!string.IsNullOrWhiteSpace(s))
        {
            var pattern = $"%{s.Trim()}%";
            q = q.Where(x => EF.Functions.ILike(x.UnitNumber, pattern));
        }
        var count = await q.CountAsync(ct);
        return (await q.OrderBy(x => x.UnitNumber).ThenBy(x => x.Id).Skip((p - 1) * ps).Take(ps).ToListAsync(ct), count);
    }

    public Task<ResidentialUnit?> GetAsync(Guid id, Guid o, Guid c, bool tracking, CancellationToken ct, bool includeInactive = false)
    {
        var q = tracking ? db.Units.AsQueryable() : db.Units.AsNoTracking();
        return q.SingleOrDefaultAsync(
            x => x.Id == id && x.OrganizationId == o && x.CommunityId == c && (includeInactive || x.IsActive),
            ct
        );
    }

    public Task<bool> NumberExistsAsync(Guid c, Guid? b, string n, Guid? e, CancellationToken ct) =>
        db.Units.AnyAsync(x => x.CommunityId == c && x.BuildingId == b && x.UnitNumber == n && (!e.HasValue || x.Id != e), ct);

    public void Add(ResidentialUnit x) => db.Add(x);
}
