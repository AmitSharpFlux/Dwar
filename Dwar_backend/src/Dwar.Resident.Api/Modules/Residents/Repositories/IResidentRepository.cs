using Dwar.Resident.Api.Modules.Residents.Entities;

namespace Dwar.Resident.Api.Modules.Residents.Repositories;

public interface IResidentRepository
{
    Task<(IReadOnlyCollection<ResidentCommunityScope>, int)> SearchAsync(
        Guid o,
        Guid c,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task<ResidentCommunityScope?> GetScopeAsync(Guid residentId, Guid o, Guid c, bool tracking, CancellationToken ct);
    Task<ResidentProfile?> GetByUserAsync(Guid userId, bool tracking, CancellationToken ct);
    Task<ResidentUnitAssignment?> GetAssignmentAsync(Guid id, Guid residentId, bool tracking, CancellationToken ct);
    Task<bool> ActiveAssignmentExistsAsync(Guid residentId, Guid unitId, CancellationToken ct);
    Task<IReadOnlyCollection<ResidentUnitAssignment>> AssignmentsAsync(Guid residentId, Guid o, Guid c, CancellationToken ct);
    void AddResident(ResidentProfile x);
    void AddScope(ResidentCommunityScope x);
    void AddAssignment(ResidentUnitAssignment x);
    void AddEvent(object x);
}
