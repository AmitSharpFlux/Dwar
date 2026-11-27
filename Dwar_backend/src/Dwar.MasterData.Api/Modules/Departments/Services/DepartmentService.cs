using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Departments.Dtos;
using Dwar.MasterData.Api.Modules.Departments.Entities;
using Dwar.MasterData.Api.Modules.Departments.Repositories;

namespace Dwar.MasterData.Api.Modules.Departments.Services;

public sealed class DepartmentService(IDepartmentRepository repository, IUnitOfWork unitOfWork) : IDepartmentService
{
    public async Task<PagedResult<DepartmentDto>> GetPagedAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct,
        bool includeInactive = false
    )
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, totalCount) = includeInactive
            ? await repository.GetPagedAsync(search, true, page, pageSize, ct)
            : await repository.GetPagedActiveAsync(search, page, pageSize, ct);
        return new PagedResult<DepartmentDto>
        {
            Items = items.Select(Map).ToArray(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<DepartmentDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetActiveByIdAsync(id, ct);
        return entity is null ? null : Map(entity);
    }

    public async Task<DepartmentDto?> CreateAsync(DepartmentCreateDto request, Guid? actorId, CancellationToken ct)
    {
        var code = NormalizeCode(request.Code);
        var name = request.Name.Trim();
        if (code.Length == 0 || name.Length == 0 || await repository.CodeExistsAsync(code, null, ct))
            return null;
        var entity = new Department
        {
            Code = code,
            Name = name,
            SortOrder = request.SortOrder,
            CreatedBy = actorId,
        };
        repository.Add(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<DepartmentDto?> UpdateAsync(Guid id, DepartmentUpdateDto request, Guid? actorId, CancellationToken ct)
    {
        var entity = await repository.GetActiveByIdAsync(id, ct);
        var code = NormalizeCode(request.Code);
        var name = request.Name.Trim();
        if (entity is null || code.Length == 0 || name.Length == 0 || await repository.CodeExistsAsync(code, id, ct))
            return null;
        entity.Code = code;
        entity.Name = name;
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

    private static DepartmentDto Map(Department entity) =>
        new(entity.Id, entity.Code, entity.Name, entity.SortOrder, entity.IsActive, entity.CreatedAt, entity.UpdatedAt);

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private static (int Page, int PageSize) NormalizePage(int page, int pageSize) => (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
}
