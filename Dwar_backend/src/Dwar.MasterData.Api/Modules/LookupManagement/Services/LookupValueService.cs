using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.LookupManagement.Dtos;
using Dwar.MasterData.Api.Modules.LookupManagement.Entities;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;

namespace Dwar.MasterData.Api.Modules.LookupManagement.Services;

public sealed class LookupValueService(
    ILookupValueRepository repository,
    ILookupTypeRepository lookupTypeRepository,
    IUnitOfWork unitOfWork
) : ILookupValueService
{
    public async Task<PagedResult<LookupValueDto>> GetPagedAsync(
        Guid? lookupTypeId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, totalCount) = await repository.GetPagedActiveAsync(lookupTypeId, search, page, pageSize, ct, includeInactive);
        return new PagedResult<LookupValueDto>
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<LookupValueDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetActiveByIdAsync(id, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<LookupValueDto?> CreateAsync(LookupValueCreateDto request, Guid? actorId, CancellationToken ct)
    {
        var code = NormalizeCode(request.Code);
        var label = request.Label.Trim();
        if (
            request.LookupTypeId == Guid.Empty
            || code.Length == 0
            || label.Length == 0
            || !await lookupTypeRepository.ActiveExistsAsync(request.LookupTypeId, ct)
            || await repository.CodeExistsAsync(request.LookupTypeId, code, null, ct)
        )
            return null;
        var entity = new LookupValue
        {
            LookupTypeId = request.LookupTypeId,
            Code = code,
            Label = label,
            SortOrder = request.SortOrder,
            CreatedBy = actorId,
        };
        repository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<LookupValueDto?> UpdateAsync(Guid id, LookupValueUpdateDto request, Guid? actorId, CancellationToken ct)
    {
        var entity = await repository.GetActiveByIdAsync(id, ct);
        var code = NormalizeCode(request.Code);
        var label = request.Label.Trim();
        if (
            entity is null
            || request.LookupTypeId == Guid.Empty
            || code.Length == 0
            || label.Length == 0
            || !await lookupTypeRepository.ActiveExistsAsync(request.LookupTypeId, ct)
            || await repository.CodeExistsAsync(request.LookupTypeId, code, id, ct)
        )
            return null;
        entity.LookupTypeId = request.LookupTypeId;
        entity.Code = code;
        entity.Label = label;
        entity.SortOrder = request.SortOrder;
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

    private static LookupValueDto Map(LookupValue entity) =>
        new(
            entity.Id,
            entity.LookupTypeId,
            entity.Code,
            entity.Label,
            entity.SortOrder,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt
        );

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private static (int Page, int PageSize) NormalizePage(int page, int pageSize) => (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
}
