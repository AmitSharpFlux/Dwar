namespace Dwar.Resident.Api.Modules.Reports.Services;

public sealed record CommunityReportDto(
    int TotalUnits,
    int OccupiedUnits,
    int VacantUnits,
    int ActiveResidents,
    int PendingApprovals,
    int Owners,
    int Tenants,
    IReadOnlyCollection<BuildingResidentCount> ResidentsByBuilding
);

public sealed record BuildingResidentCount(Guid? BuildingId, string Label, int ResidentCount);

public interface IResidentReportService
{
    Task<CommunityReportDto?> CommunityAsync(Guid o, Guid c, CancellationToken ct);
}
