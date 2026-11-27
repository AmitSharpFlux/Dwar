using System.Security.Claims;
using System.Text.Json;
using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Modules.Memberships.Controllers;

public sealed record MobileCommunityScopeDto(Guid OrganizationId, string OrganizationName, Guid CommunityId, string CommunityName);

[ApiController, Route("api/scope-access"), Authorize]
public sealed class ScopeAccessController(OrganizationDbContext db, IHttpClientFactory clients) : ControllerBase
{
    private static readonly Guid Active = Guid.Parse("40000000-0000-0000-0000-000000000002");

    [HttpGet("me/communities")]
    public async Task<IActionResult> MyCommunities(CancellationToken ct)
    {
        var user = UserId();
        var items = await db
            .CommunityMemberships.AsNoTracking()
            .Where(m =>
                m.UserId == user
                && m.IsActive
                && m.StatusId == Active
                && m.Community.IsActive
                && m.Community.Organization.IsActive
                && m.Community.Organization.Memberships.Any(o => o.UserId == user && o.IsActive && o.StatusId == Active)
            )
            .OrderBy(m => m.Community.Organization.Name)
            .ThenBy(m => m.Community.Name)
            .Select(m => new MobileCommunityScopeDto(
                m.Community.OrganizationId,
                m.Community.Organization.Name,
                m.CommunityId,
                m.Community.Name
            ))
            .ToArrayAsync(ct);
        return Ok(ApiResponse<IReadOnlyCollection<MobileCommunityScopeDto>>.Ok(items));
    }

    [HttpGet("communities/{communityId:guid}")]
    public async Task<IActionResult> Community(Guid communityId, [FromQuery] string permission, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(permission))
            return BadRequest(ApiResponse<object>.Fail("Permission is required."));
        var user = UserId();
        var membership = await db
            .CommunityMemberships.AsNoTracking()
            .Where(m =>
                m.CommunityId == communityId
                && m.UserId == user
                && m.IsActive
                && m.StatusId == Active
                && m.Community.IsActive
                && m.Community.Organization.IsActive
                && m.Community.Organization.Memberships.Any(o => o.UserId == user && o.IsActive && o.StatusId == Active)
            )
            .Select(m => new { m.RoleId })
            .SingleOrDefaultAsync(ct);
        if (membership is null)
            return NotFound(ApiResponse<object>.Fail("Community scope is not accessible."));
        var client = clients.CreateClient("IdentityApi");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/roles/{membership.RoleId}/permission-codes");
        if (Request.Headers.TryGetValue("Authorization", out var auth))
            request.Headers.TryAddWithoutValidation("Authorization", auth.ToString());
        using var response = await client.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return Forbid();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
        var allowed = json
            .RootElement.GetProperty("data")
            .EnumerateArray()
            .Any(x => string.Equals(x.GetProperty("code").GetString(), permission, StringComparison.OrdinalIgnoreCase));
        return allowed ? Ok(ApiResponse<object>.Ok(new { communityId, permission })) : Forbid();
    }

    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
