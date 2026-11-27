using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Residents.Dtos;

namespace Dwar.Resident.Api.Modules.Residents.Services;

public interface IResidentService
{
    Task<PagedResult<ResidentDto>> SearchAsync(Guid o, Guid c, string? s, int p, int ps, bool contacts, CancellationToken ct);
    Task<ResidentDto?> GetAsync(Guid id, Guid o, Guid c, bool contacts, CancellationToken ct);
    Task<ResidentDto?> CreateAsync(ResidentCreateRequest r, Guid actor, CancellationToken ct);
    Task<ResidentDto?> UpdateAsync(Guid id, Guid o, Guid c, ResidentUpdateRequest r, Guid actor, CancellationToken ct);
    Task<bool> TransitionAsync(Guid id, Guid o, Guid c, string action, string? reason, Guid actor, CancellationToken ct);
    Task<IReadOnlyCollection<AssignmentDto>> AssignmentsAsync(Guid id, Guid o, Guid c, CancellationToken ct);
    Task<AssignmentDto?> AssignAsync(Guid id, Guid o, Guid c, AssignmentRequest r, Guid actor, CancellationToken ct);
    Task<bool> RemoveAssignmentAsync(Guid residentId, Guid assignmentId, Guid o, Guid c, Guid actor, CancellationToken ct);
    Task<ResidentDto?> MyProfileAsync(Guid userId, CancellationToken ct);
}
