using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Dropdowns.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Identity.Api.Modules.Dropdowns.Services.Providers;

public sealed class UserDropdownProvider(IdentityDbContext db) : IDropdownProvider
{
    public async Task<PagedResult<DropdownItemDto>> GetItemsAsync(string? search, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.Users.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var p = $"%{search.Trim()}%";
            q = q.Where(x => EF.Functions.ILike(x.Email, p));
        }
        var count = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new DropdownItemDto(x.Id.ToString(), x.Email))
            .ToListAsync(ct);
        return new()
        {
            Items = items,
            TotalCount = count,
            Page = page,
            PageSize = pageSize,
        };
    }
}
