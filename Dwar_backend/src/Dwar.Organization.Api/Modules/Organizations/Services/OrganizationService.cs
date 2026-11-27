using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Organizations.Dtos;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Dwar.Organization.Api.Modules.Organizations.Repositories;

namespace Dwar.Organization.Api.Modules.Organizations.Services;

public sealed class OrganizationService(IOrganizationRepository repository, IUnitOfWork unitOfWork) : IOrganizationService
{
    public async Task<PagedResult<OrganizationDto>> SearchAsync(
        Guid userId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        (page, pageSize) = (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
        var (items, total) = await repository.SearchAccessibleAsync(userId, search, page, pageSize, ct, includeInactive);
        return new()
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<OrganizationDto?> GetAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var entity = await repository.GetAccessibleAsync(id, userId, false, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<OrganizationDto?> CreateAsync(OrganizationCreateDto request, Guid userId, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (code.Length == 0 || name.Length == 0 || await repository.CodeExistsAsync(code, null, ct))
            return null;
        var organization = new OrganizationRecord
        {
            Code = code,
            Name = name,
            Description = request.Description?.Trim(),
            CreatedBy = userId,
        };
        repository.Add(organization);
        repository.AddMembership(
            new OrganizationMembership
            {
                Organization = organization,
                UserId = userId,
                RoleId = Guid.Parse("10000000-0000-0000-0000-000000000001"),
                StatusId = Guid.Parse("40000000-0000-0000-0000-000000000002"),
                CreatedBy = userId,
            }
        );
        await unitOfWork.SaveChangesAsync(ct);
        return Map(organization);
    }

    public async Task<OrganizationDto?> UpdateAsync(Guid id, OrganizationUpdateDto request, Guid userId, CancellationToken ct)
    {
        var entity = await repository.GetAccessibleAsync(id, userId, true, ct);
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (entity is null || code.Length == 0 || name.Length == 0 || await repository.CodeExistsAsync(code, id, ct))
            return null;
        entity.Code = code;
        entity.Name = name;
        entity.Description = request.Description?.Trim();
        Audit(entity, userId);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<bool> DeactivateAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var entity = await repository.GetAccessibleAsync(id, userId, true, ct);
        if (entity is null)
            return false;
        entity.IsActive = false;
        Audit(entity, userId);
        await unitOfWork.SaveChangesAsync(ct);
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
            Audit(entity, userId);
            await unitOfWork.SaveChangesAsync(ct);
        }
        return true;
    }

    private static OrganizationDto Map(OrganizationRecord x) =>
        new(x.Id, x.Code, x.Name, x.Description, x.IsActive, x.CreatedAt, x.UpdatedAt);

    private static void Audit(AuditableEntity x, Guid userId)
    {
        x.UpdatedAt = DateTimeOffset.UtcNow;
        x.UpdatedBy = userId;
    }
}
