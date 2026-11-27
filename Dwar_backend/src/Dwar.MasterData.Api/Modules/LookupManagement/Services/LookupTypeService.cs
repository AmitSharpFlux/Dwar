using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.LookupManagement.Dtos;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Services;

public sealed class LookupTypeService(ILookupTypeRepository repository, IUnitOfWork unitOfWork) : ILookupTypeService
{
    public async Task<PagedResult<LookupTypeDto>> GetPagedAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, totalCount) = await repository.GetPagedActiveAsync(search, page, pageSize, ct, includeInactive);
        return new PagedResult<LookupTypeDto>
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<LookupTypeDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetActiveByIdAsync(id, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<LookupTypeDto?> CreateAsync(LookupTypeCreateDto request, Guid? actorId, CancellationToken ct)
    {
        var code = NormalizeCode(request.Code);
        var name = request.Name.Trim();
        if (code.Length == 0 || name.Length == 0 || await repository.CodeExistsAsync(code, null, ct))
            return null;
        var entity = new LookupType
        {
            Code = code,
            Name = name,
            Description = request.Description?.Trim(),
            CreatedBy = actorId,
        };
        repository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<LookupTypeDto?> UpdateAsync(Guid id, LookupTypeUpdateDto request, Guid? actorId, CancellationToken ct)
    {
        var entity = await repository.GetActiveByIdAsync(id, ct);
        var code = NormalizeCode(request.Code);
        var name = request.Name.Trim();
        if (entity is null || code.Length == 0 || name.Length == 0 || await repository.CodeExistsAsync(code, id, ct))
            return null;
        entity.Code = code;
        entity.Name = name;
        entity.Description = request.Description?.Trim();
        entity.UpdatedAt = DateTimeOffset.UtcNow;
        entity.UpdatedBy = actorId;
        await unitOfWork.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<bool> DeactivateAsync(Guid id, Guid? actorId, CancellationToken ct)
    {
        var entity = await repository.GetActiveByIdAsync(id, ct);
        if (entity is null)
            return false;
        entity.IsActive = false;
        entity.UpdatedAt = DateTimeOffset.UtcNow;
        entity.UpdatedBy = actorId;
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ReactivateAsync(Guid id, Guid? actorId, CancellationToken ct)
    {
        var entity = await repository.GetAnyByIdAsync(id, ct);
        if (entity is null)
            return false;
        if (!entity.IsActive)
        {
            entity.IsActive = true;
            entity.UpdatedAt = DateTimeOffset.UtcNow;
            entity.UpdatedBy = actorId;
            await unitOfWork.SaveChangesAsync(ct);
        }
        return true;
    }

    private static LookupTypeDto Map(LookupType entity) =>
        new(entity.Id, entity.Code, entity.Name, entity.Description, entity.IsActive, entity.CreatedAt, entity.UpdatedAt);

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private static (int Page, int PageSize) NormalizePage(int page, int pageSize) => (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
}
