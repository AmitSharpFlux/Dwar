using System.Text.Json;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Microsoft.AspNetCore.Authorization;

namespace Dwar.Resident.Api.Infrastructure.External;

public interface IExternalDirectory
{
    Task<bool> OrganizationAccessibleAsync(Guid organizationId, CancellationToken ct);
    Task<bool> CommunityAccessibleAsync(Guid communityId, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> LookupValueExistsAsync(Guid valueId, CancellationToken ct);

    /// <summary>Communities the signed-in user is a member of (any role).</summary>
    Task<IReadOnlyCollection<GateCommunityDto>> MyCommunitiesAsync(CancellationToken ct);

    /// <summary>Whether the signed-in user's role in the community grants this permission.</summary>
    Task<bool> CommunityPermissionAsync(Guid communityId, string permission, CancellationToken ct);

    /// <summary>Users of the community whose role grants the permission (e.g. helpdesk staff or managers).</summary>
    Task<Guid[]> CommunityMembersAsync(Guid communityId, string permission, CancellationToken ct);

    /// <summary>Email addresses of users, for names in lists. Unknown ids are left out.</summary>
    Task<Dictionary<Guid, string>> UserEmailsAsync(IEnumerable<Guid> userIds, CancellationToken ct);
}

public sealed class ExternalDirectory(IHttpClientFactory clients, IHttpContextAccessor context) : IExternalDirectory
{
    public Task<bool> OrganizationAccessibleAsync(Guid id, CancellationToken ct) =>
        Exists("OrganizationApi", $"api/organizations/{id}", ct);

    public Task<bool> CommunityAccessibleAsync(Guid id, CancellationToken ct)
    {
        var permission = context
            .HttpContext?.GetEndpoint()
            ?.Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Select(x => x.Policy)
            .LastOrDefault(x => !string.IsNullOrWhiteSpace(x));
        return string.IsNullOrWhiteSpace(permission)
            ? Task.FromResult(false)
            : Exists("OrganizationApi", $"api/scope-access/communities/{id}?permission={Uri.EscapeDataString(permission)}", ct);
    }

    public Task<bool> UserExistsAsync(Guid id, CancellationToken ct) => Exists("IdentityApi", $"api/users/{id}", ct);

    public Task<bool> LookupValueExistsAsync(Guid id, CancellationToken ct) => Exists("MasterDataApi", $"api/lookup-values/{id}", ct);

    public async Task<IReadOnlyCollection<GateCommunityDto>> MyCommunitiesAsync(CancellationToken ct)
    {
        var client = clients.CreateClient("OrganizationApi");
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/scope-access/me/communities");
        var auth = context.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(auth))
            request.Headers.TryAddWithoutValidation("Authorization", auth);
        using var response = await client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return [];
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        // The Organization API returns camelCase JSON; web defaults make property matching case-insensitive.
        return json.RootElement.GetProperty("data").Deserialize<GateCommunityDto[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? [];
    }

    public Task<bool> CommunityPermissionAsync(Guid communityId, string permission, CancellationToken ct) =>
        Exists("OrganizationApi", $"api/scope-access/communities/{communityId}?permission={Uri.EscapeDataString(permission)}", ct);

    public async Task<Guid[]> CommunityMembersAsync(Guid communityId, string permission, CancellationToken ct)
    {
        using var json = await GetJson("OrganizationApi", $"api/scope-access/communities/{communityId}/members?permission={Uri.EscapeDataString(permission)}", ct);
        return json is null ? [] : json.RootElement.GetProperty("data").EnumerateArray().Select(x => x.GetGuid()).ToArray();
    }

    public async Task<Dictionary<Guid, string>> UserEmailsAsync(IEnumerable<Guid> userIds, CancellationToken ct)
    {
        var ids = userIds.Distinct().Take(100).ToArray();
        if (ids.Length == 0)
            return [];
        using var json = await GetJson("IdentityApi", $"api/dropdowns/users?ids={string.Join(',', ids)}", ct);
        return json is null
            ? []
            : json.RootElement.GetProperty("data").GetProperty("items").EnumerateArray()
                .ToDictionary(x => Guid.Parse(x.GetProperty("value").GetString()!), x => x.GetProperty("label").GetString() ?? string.Empty);
    }

    private async Task<JsonDocument?> GetJson(string clientName, string path, CancellationToken ct)
    {
        var client = clients.CreateClient(clientName);
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        var auth = context.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(auth))
            request.Headers.TryAddWithoutValidation("Authorization", auth);
        using var response = await client.SendAsync(request, ct);
        return response.IsSuccessStatusCode ? await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct) : null;
    }

    private async Task<bool> Exists(string clientName, string path, CancellationToken ct)
    {
        var client = clients.CreateClient(clientName);
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        var auth = context.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(auth))
            request.Headers.TryAddWithoutValidation("Authorization", auth);
        using var response = await client.SendAsync(request, ct);
        return response.IsSuccessStatusCode;
    }
}
