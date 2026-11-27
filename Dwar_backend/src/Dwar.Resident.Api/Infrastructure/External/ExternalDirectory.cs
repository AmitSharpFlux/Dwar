using Microsoft.AspNetCore.Authorization;

namespace Dwar.Resident.Api.Infrastructure.External;

public interface IExternalDirectory
{
    Task<bool> OrganizationAccessibleAsync(Guid organizationId, CancellationToken ct);
    Task<bool> CommunityAccessibleAsync(Guid communityId, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> LookupValueExistsAsync(Guid valueId, CancellationToken ct);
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
