using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Reports.Services;

public sealed class ResidentReportService(ResidentDbContext db, IExternalDirectory external) : IResidentReportService
{
    private static readonly Guid Occupied = Guid.Parse("51000000-0000-0000-0000-000000000021"),
        Vacant = Guid.Parse("51000000-0000-0000-0000-000000000022"),
        Owner = Guid.Parse("51000000-0000-0000-0000-000000000031"),
        Tenant = Guid.Parse("51000000-0000-0000-0000-000000000032");

    public async Task<CommunityReportDto?> CommunityAsync(Guid o, Guid c, CancellationToken ct)
    {
        if (!await external.OrganizationAccessibleAsync(o, ct) || !await external.CommunityAccessibleAsync(c, ct))
            return null;
        var units = db.Units.Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive);
        var scopes = db.ResidentCommunityScopes.Where(x =>
            x.OrganizationId == o && x.CommunityId == c && x.IsActive && x.Resident.IsActive
        );
        var byBuilding = await (
            from a in db.ResidentUnitAssignments
            where a.IsActive
            join u in units on a.UnitId equals u.Id
            group a by u.BuildingId into g
            select new { BuildingId = g.Key, Count = g.Select(x => x.ResidentId).Distinct().Count() }
        ).ToListAsync(ct);
        var buildingIds = byBuilding.Where(x => x.BuildingId.HasValue).Select(x => x.BuildingId!.Value).ToArray();
        var buildingNames = await db.Buildings.Where(x => buildingIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var residentsByBuilding = byBuilding
            .Select(x => new BuildingResidentCount(
                x.BuildingId,
                x.BuildingId is Guid id ? buildingNames.GetValueOrDefault(id, "Building") : "Standalone",
                x.Count
            ))
            .OrderBy(x => x.Label)
            .ToList();
        return new(
            await units.CountAsync(ct),
            await units.CountAsync(x => x.OccupancyStatusId == Occupied, ct),
            await units.CountAsync(x => x.OccupancyStatusId == Vacant, ct),
            await scopes.CountAsync(x => x.ApprovalStatusCode == "APPROVED", ct),
            await scopes.CountAsync(x => x.ApprovalStatusCode == "PENDING", ct),
            // Owners/tenants are counted among approved residents only, consistent with "active residents".
            await scopes.CountAsync(x => x.ApprovalStatusCode == "APPROVED" && x.Resident.ResidentTypeId == Owner, ct),
            await scopes.CountAsync(x => x.ApprovalStatusCode == "APPROVED" && x.Resident.ResidentTypeId == Tenant, ct),
            residentsByBuilding
        );
    }
}
