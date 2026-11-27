using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Units.Dtos;

namespace Dwar.Resident.Api.Modules.Units.Services;

public interface IUnitService
{
    Task<PagedResult<UnitDto>> SearchAsync(
        Guid o,
        Guid c,
        Guid? b,
        string? s,
        int p,
        int ps,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<UnitDto?> GetAsync(Guid id, Guid o, Guid c, CancellationToken ct);
    Task<UnitDto?> CreateAsync(UnitRequest r, Guid actor, CancellationToken ct);
    Task<UnitDto?> UpdateAsync(Guid id, UnitRequest r, Guid actor, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid o, Guid c, Guid actor, CancellationToken ct);
    Task<bool> ReactivateAsync(Guid id, Guid o, Guid c, Guid actor, CancellationToken ct);
}
