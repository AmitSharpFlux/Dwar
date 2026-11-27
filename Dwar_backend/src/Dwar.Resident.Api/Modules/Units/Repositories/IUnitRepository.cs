using Dwar.Resident.Api.Modules.Units.Entities;

namespace Dwar.Resident.Api.Modules.Units.Repositories;

public interface IUnitRepository
{
    Task<(IReadOnlyCollection<ResidentialUnit>, int)> SearchAsync(
        Guid o,
        Guid c,
        Guid? b,
        string? s,
        int p,
        int ps,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<ResidentialUnit?> GetAsync(Guid id, Guid o, Guid c, bool tracking, CancellationToken ct, bool includeInactive = false);
    Task<bool> NumberExistsAsync(Guid c, Guid? b, string number, Guid? exclude, CancellationToken ct);
    void Add(ResidentialUnit unit);
}
