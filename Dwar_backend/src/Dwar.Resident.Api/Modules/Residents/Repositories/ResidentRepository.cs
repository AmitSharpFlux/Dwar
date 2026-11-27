using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Residents.Repositories;

public sealed class ResidentRepository(ResidentDbContext db) : IResidentRepository
{
    public async Task<(IReadOnlyCollection<ResidentCommunityScope>, int)> SearchAsync(
        Guid o,
        Guid c,
        string? s,
        int p,
        int ps,
        CancellationToken ct
    )
    {
        var q = db
            .ResidentCommunityScopes.AsNoTracking()
            .Include(x => x.Resident)
            .Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive && x.Resident.IsActive);
        if (!string.IsNullOrWhiteSpace(s))
        {
            var pattern = $"%{s.Trim()}%";
            q = q.Where(x =>
                EF.Functions.ILike(x.Resident.FirstName, pattern)
                || EF.Functions.ILike(x.Resident.LastName, pattern)
                || x.Resident.Email != null && EF.Functions.ILike(x.Resident.Email, pattern)
            );
        }
        var count = await q.CountAsync(ct);
        return (
            await q.OrderBy(x => x.Resident.LastName)
                .ThenBy(x => x.Resident.FirstName)
                .ThenBy(x => x.Id)
                .Skip((p - 1) * ps)
                .Take(ps)
                .ToListAsync(ct),
            count
        );
    }

    public Task<ResidentCommunityScope?> GetScopeAsync(Guid r, Guid o, Guid c, bool tracking, CancellationToken ct)
    {
        var q = db.ResidentCommunityScopes.Include(x => x.Resident).AsQueryable();
        if (!tracking)
            q = q.AsNoTracking();
        return q.SingleOrDefaultAsync(x => x.ResidentId == r && x.OrganizationId == o && x.CommunityId == c && x.IsActive, ct);
    }

    public Task<ResidentProfile?> GetByUserAsync(Guid user, bool tracking, CancellationToken ct)
    {
        var q = db.Residents.Include(x => x.Scopes).AsQueryable();
        if (!tracking)
            q = q.AsNoTracking();
        return q.SingleOrDefaultAsync(x => x.UserId == user && x.IsActive, ct);
    }

    public Task<ResidentUnitAssignment?> GetAssignmentAsync(Guid id, Guid resident, bool tracking, CancellationToken ct)
    {
        var q = db.ResidentUnitAssignments.Include(x => x.ResidentScope).AsQueryable();
        if (!tracking)
            q = q.AsNoTracking();
        return q.SingleOrDefaultAsync(x => x.Id == id && x.ResidentId == resident && x.IsActive, ct);
    }

    public Task<bool> ActiveAssignmentExistsAsync(Guid r, Guid u, CancellationToken ct) =>
        db.ResidentUnitAssignments.AnyAsync(x => x.ResidentId == r && x.UnitId == u && x.IsActive, ct);

    public async Task<IReadOnlyCollection<ResidentUnitAssignment>> AssignmentsAsync(Guid r, Guid o, Guid c, CancellationToken ct) =>
        await db
            .ResidentUnitAssignments.AsNoTracking()
            .Include(x => x.ResidentScope)
            .Where(x => x.ResidentId == r && x.ResidentScope.OrganizationId == o && x.ResidentScope.CommunityId == c && x.IsActive)
            .OrderBy(x => x.StartDate)
            .ToListAsync(ct);

    public void AddResident(ResidentProfile x) => db.Add(x);

    public void AddScope(ResidentCommunityScope x) => db.Add(x);

    public void AddAssignment(ResidentUnitAssignment x) => db.Add(x);

    public void AddEvent(object x) => db.Add(x);
}
