using Dwar.MasterData.Api.Modules.Departments.Entities;

namespace Dwar.MasterData.Api.Modules.Departments.Repositories;

public interface IDepartmentRepository
{
    Task<(IReadOnlyCollection<Department> Items, int TotalCount)> GetPagedActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task<(IReadOnlyCollection<Department> Items, int TotalCount)> GetPagedAsync(
        string? search,
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task<Department?> GetActiveByIdAsync(Guid id, CancellationToken ct);
    Task<Department?> GetAnyByIdAsync(Guid id, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken ct);
    Task<(IReadOnlyCollection<Department> Items, int TotalCount)> SearchActiveAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    );
    void Add(Department department);
}
