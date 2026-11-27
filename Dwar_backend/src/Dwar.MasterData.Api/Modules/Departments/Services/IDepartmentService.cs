using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Modules.Departments.Dtos;

namespace Dwar.MasterData.Api.Modules.Departments.Services;

public interface IDepartmentService
{
    Task<PagedResult<DepartmentDto>> GetPagedAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    );
    Task<DepartmentDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<DepartmentDto?> CreateAsync(DepartmentCreateDto request, Guid? actorId, CancellationToken ct);
    Task<DepartmentDto?> UpdateAsync(Guid id, DepartmentUpdateDto request, Guid? actorId, CancellationToken ct);
    Task<bool> DeactivateAsync(Guid id, Guid? actorId, CancellationToken ct);
    Task<bool> ReactivateAsync(Guid id, Guid? actorId, CancellationToken ct);
}
