using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Buildings.Repositories;
using Dwar.Resident.Api.Modules.Units.Dtos;
using Dwar.Resident.Api.Modules.Units.Entities;
using Dwar.Resident.Api.Modules.Units.Repositories;

namespace Dwar.Resident.Api.Modules.Units.Services;

public sealed class UnitService(IUnitRepository repo, IBuildingRepository buildings, IExternalDirectory external, IUnitOfWork uow)
    : IUnitService
{
    public async Task<PagedResult<UnitDto>> SearchAsync(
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
        if (!await Scope(o, c, ct))
            return new() { Page = p, PageSize = ps };
        var (items, count) = await repo.SearchAsync(o, c, b, s, p, ps, ct, includeInactive);
        return new()
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = count,
            Page = p,
            PageSize = ps,
        };
    }

    public async Task<UnitDto?> GetAsync(Guid id, Guid o, Guid c, CancellationToken ct) =>
        await Scope(o, c, ct) && await repo.GetAsync(id, o, c, false, ct) is { } x ? Map(x) : null;

    public async Task<UnitDto?> CreateAsync(UnitRequest r, Guid actor, CancellationToken ct)
    {
        if (!await Valid(r, ct))
            return null;
        var n = r.UnitNumber.Trim().ToUpperInvariant();
        if (await repo.NumberExistsAsync(r.CommunityId!.Value, r.BuildingId, n, null, ct))
            return null;
        var x = new ResidentialUnit
        {
            OrganizationId = r.OrganizationId!.Value,
            CommunityId = r.CommunityId.Value,
            BuildingId = r.BuildingId,
            UnitNumber = n,
            FloorNumber = r.FloorNumber?.Trim(),
            AreaSqFt = r.AreaSqFt,
            UnitTypeId = r.UnitTypeId!.Value,
            OccupancyStatusId = r.OccupancyStatusId!.Value,
            CreatedBy = actor,
        };
        repo.Add(x);
        await uow.SaveChangesAsync(ct);
        return Map(x);
    }

    public async Task<UnitDto?> UpdateAsync(Guid id, UnitRequest r, Guid actor, CancellationToken ct)
    {
        if (!await Valid(r, ct))
            return null;
        var x = await repo.GetAsync(id, r.OrganizationId!.Value, r.CommunityId!.Value, true, ct);
        var n = r.UnitNumber.Trim().ToUpperInvariant();
        if (x is null || await repo.NumberExistsAsync(r.CommunityId.Value, r.BuildingId, n, id, ct))
            return null;
        x.BuildingId = r.BuildingId;
        x.UnitNumber = n;
        x.FloorNumber = r.FloorNumber?.Trim();
        x.AreaSqFt = r.AreaSqFt;
        x.UnitTypeId = r.UnitTypeId!.Value;
        x.OccupancyStatusId = r.OccupancyStatusId!.Value;
        x.UpdatedAt = DateTimeOffset.UtcNow;
        x.UpdatedBy = actor;
        await uow.SaveChangesAsync(ct);
        return Map(x);
    }

    public async Task<bool> DeactivateAsync(Guid id, Guid o, Guid c, Guid actor, CancellationToken ct)
    {
        if (!await Scope(o, c, ct))
            return false;
        var x = await repo.GetAsync(id, o, c, true, ct);
        if (x is null)
            return false;
        x.IsActive = false;
        x.UpdatedAt = DateTimeOffset.UtcNow;
        x.UpdatedBy = actor;
        await uow.SaveChangesAsync(ct);
        return true;
    }

    private async Task<bool> Valid(UnitRequest r, CancellationToken ct)
    {
        if (
            !await Scope(r.OrganizationId!.Value, r.CommunityId!.Value, ct)
            || !await external.LookupValueExistsAsync(r.UnitTypeId!.Value, ct)
            || !await external.LookupValueExistsAsync(r.OccupancyStatusId!.Value, ct)
        )
            return false;
        return !r.BuildingId.HasValue
            || await buildings.GetAsync(r.BuildingId.Value, r.OrganizationId.Value, r.CommunityId.Value, false, ct) is not null;
    }

    public async Task<bool> ReactivateAsync(Guid id, Guid o, Guid c, Guid actor, CancellationToken ct)
    {
        if (!await Scope(o, c, ct))
            return false;
        var x = await repo.GetAsync(id, o, c, true, ct, includeInactive: true);
        if (x is null)
            return false;
        if (!x.IsActive)
        {
            x.IsActive = true;
            x.UpdatedAt = DateTimeOffset.UtcNow;
            x.UpdatedBy = actor;
            await uow.SaveChangesAsync(ct);
        }
        return true;
    }

    private async Task<bool> Scope(Guid o, Guid c, CancellationToken ct) =>
        await external.OrganizationAccessibleAsync(o, ct) && await external.CommunityAccessibleAsync(c, ct);

    private static UnitDto Map(ResidentialUnit x) =>
        new(
            x.Id,
            x.OrganizationId,
            x.CommunityId,
            x.BuildingId,
            x.UnitNumber,
            x.FloorNumber,
            x.UnitTypeId,
            x.OccupancyStatusId,
            x.IsActive,
            x.AreaSqFt
        );
}
