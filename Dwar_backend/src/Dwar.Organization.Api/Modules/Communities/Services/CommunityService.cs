using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Communities.Dtos;
using Dwar.Organization.Api.Modules.Communities.Entities;
using Dwar.Organization.Api.Modules.Communities.Repositories;

namespace Dwar.Organization.Api.Modules.Communities.Services;

public sealed class CommunityService(ICommunityRepository repository, IUnitOfWork unit) : ICommunityService
{
    public async Task<PagedResult<CommunityDto>> SearchAsync(
        Guid userId,
        Guid? organizationId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        (page, pageSize) = (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
        var (items, total) = await repository.SearchAccessibleAsync(userId, organizationId, search, page, pageSize, ct, includeInactive);
        return new()
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<CommunityDto?> GetAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var entity = await repository.GetAccessibleAsync(id, userId, false, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<CommunityDto?> CreateAsync(CommunityCreateDto request, Guid userId, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (
            request.OrganizationId == Guid.Empty
            || code.Length == 0
            || name.Length == 0
            || !await repository.OrganizationAccessibleAsync(request.OrganizationId, userId, ct)
            || await repository.CodeExistsAsync(request.OrganizationId, code, null, ct)
        )
            return null;
        var entity = new Community
        {
            OrganizationId = request.OrganizationId,
            Code = code,
            Name = name,
            Description = request.Description?.Trim(),
            CreatedBy = userId,
        };
        repository.Add(entity);
        await unit.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<CommunityDto?> UpdateAsync(Guid id, CommunityUpdateDto request, Guid userId, CancellationToken ct)
    {
        var entity = await repository.GetAccessibleAsync(id, userId, true, ct);
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (
            entity is null
            || request.OrganizationId == Guid.Empty
            || code.Length == 0
            || name.Length == 0
            || !await repository.OrganizationAccessibleAsync(request.OrganizationId, userId, ct)
            || await repository.CodeExistsAsync(request.OrganizationId, code, id, ct)
        )
            return null;
        entity.OrganizationId = request.OrganizationId;
        entity.Code = code;
        entity.Name = name;
        entity.Description = request.Description?.Trim();
        entity.UpdatedAt = DateTimeOffset.UtcNow;
        entity.UpdatedBy = userId;
        await unit.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<bool> DeactivateAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var entity = await repository.GetAccessibleAsync(id, userId, true, ct);
        if (entity is null)
            return false;
        entity.IsActive = false;
        entity.UpdatedAt = DateTimeOffset.UtcNow;
        entity.UpdatedBy = userId;
        await unit.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ReactivateAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var entity = await repository.GetAccessibleAsync(id, userId, true, ct, includeInactive: true);
        if (entity is null)
            return false;
        if (!entity.IsActive)
        {
            entity.IsActive = true;
            entity.UpdatedAt = DateTimeOffset.UtcNow;
            entity.UpdatedBy = userId;
            await unit.SaveChangesAsync(ct);
        }
        return true;
    }

    private static CommunityDto Map(Community x) =>
        new(
            x.Id,
            x.OrganizationId,
            x.Organization?.Name ?? string.Empty,
            x.Code,
            x.Name,
            x.Description,
            x.IsActive,
            x.CreatedAt,
            x.UpdatedAt
        );
}
