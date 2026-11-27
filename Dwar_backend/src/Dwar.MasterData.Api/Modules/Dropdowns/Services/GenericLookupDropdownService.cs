using System.Text;
using Dwar.MasterData.Api.Common;
using Dwar.MasterData.Api.Modules.Dropdowns.Dtos;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;

namespace Dwar.MasterData.Api.Modules.Dropdowns.Services;

public sealed class GenericLookupDropdownService(ILookupTypeRepository lookupTypeRepository, ILookupValueRepository lookupValueRepository)
    : IGenericLookupDropdownService
{
    public async Task<PagedResult<DropdownItemDto>?> GetItemsAsync(string key, string? search, int page, int pageSize, CancellationToken ct)
    {
        var code = NormalizeKey(key);
        if (code is null)
            return null;

        var lookupType = await lookupTypeRepository.GetActiveByCodeAsync(code, ct);
        if (lookupType is null)
            return null;

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var (items, totalCount) = await lookupValueRepository.GetPagedActiveAsync(lookupType.Id, search, page, pageSize, ct);

        return new PagedResult<DropdownItemDto>
        {
            Items = items.Select(item => new DropdownItemDto(item.Id.ToString(), item.Label)).ToArray(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    internal static string? NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        var result = new StringBuilder(key.Length);
        var separatorPending = false;
        foreach (var character in key.Trim())
        {
            if (char.IsLetterOrDigit(character))
            {
                if (separatorPending && result.Length > 0)
                    result.Append('_');
                result.Append(char.ToUpperInvariant(character));
                separatorPending = false;
            }
            else if (character is '-' or '_' || char.IsWhiteSpace(character))
            {
                separatorPending = true;
            }
            else
            {
                return null;
            }
        }

        return result.Length == 0 ? null : result.ToString();
    }
}
