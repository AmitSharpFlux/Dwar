using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Buildings.Dtos;
using Dwar.Resident.Api.Modules.Buildings.Entities;
using Dwar.Resident.Api.Modules.Buildings.Repositories;

namespace Dwar.Resident.Api.Modules.Buildings.Services;

public sealed class BuildingService(IBuildingRepository repo, IExternalDirectory external, IUnitOfWork uow) : IBuildingService
{
    public async Task<PagedResult<BuildingDto>> SearchAsync(
        Guid o,
        Guid c,
        string? s,
        int p,
        int ps,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        if (!await Scope(o, c, ct))
            return new() { Page = p, PageSize = ps };
        var (items, count) = await repo.SearchAsync(o, c, s, p, ps, ct, includeInactive);
        return new()
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = count,
            Page = p,
            PageSize = ps,
        };
    }

    public async Task<BuildingDto?> GetAsync(Guid id, Guid o, Guid c, CancellationToken ct) =>
        await Scope(o, c, ct) && await repo.GetAsync(id, o, c, false, ct) is { } x ? Map(x) : null;

    public async Task<BuildingDto?> CreateAsync(BuildingRequest r, Guid actor, CancellationToken ct)
    {
        if (!await Scope(r.OrganizationId!.Value, r.CommunityId!.Value, ct))
            return null;
        var code = r.Code.Trim().ToUpperInvariant();
        if (await repo.CodeExistsAsync(r.CommunityId.Value, code, null, ct))
            return null;
        var x = new Building
        {
            OrganizationId = r.OrganizationId.Value,
            CommunityId = r.CommunityId.Value,
            Code = code,
            Name = r.Name.Trim(),
            CreatedBy = actor,
        };
        repo.Add(x);
        await uow.SaveChangesAsync(ct);
        return Map(x);
    }

    public async Task<BuildingDto?> UpdateAsync(Guid id, BuildingRequest r, Guid actor, CancellationToken ct)
    {
        if (!await Scope(r.OrganizationId!.Value, r.CommunityId!.Value, ct))
            return null;
        var x = await repo.GetAsync(id, r.OrganizationId.Value, r.CommunityId.Value, true, ct);
        var code = r.Code.Trim().ToUpperInvariant();
        if (x is null || await repo.CodeExistsAsync(r.CommunityId.Value, code, id, ct))
            return null;
        x.Code = code;
        x.Name = r.Name.Trim();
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

    private static BuildingDto Map(Building x) => new(x.Id, x.OrganizationId, x.CommunityId, x.Code, x.Name, x.IsActive, x.CreatedAt);
}
