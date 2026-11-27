using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Residents.Dtos;
using Dwar.Resident.Api.Modules.Residents.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.MobileSelfService.Controllers;

public sealed record MobileCommunityDto(Guid OrganizationId, string OrganizationName, Guid CommunityId, string CommunityName);

public sealed record MobileScopeDto(
    Guid ScopeId,
    Guid OrganizationId,
    string OrganizationName,
    Guid CommunityId,
    string CommunityName,
    Guid ApprovalStatusId,
    string ApprovalStatusCode,
    string? RejectionReason,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? ApprovedAt,
    IReadOnlyCollection<string> AllowedActions
);

public sealed record MobileUnitDto(
    Guid AssignmentId,
    Guid CommunityId,
    string CommunityName,
    Guid? BuildingId,
    string? BuildingName,
    Guid UnitId,
    string UnitNumber,
    string? FloorNumber,
    Guid RelationshipTypeId,
    bool IsPrimaryContact,
    DateOnly StartDate,
    DateOnly? EndDate
);

public sealed record MobileOverviewDto(
    ResidentDto Profile,
    IReadOnlyCollection<string> Permissions,
    IReadOnlyCollection<MobileScopeDto> CommunityScopes,
    IReadOnlyCollection<MobileUnitDto> UnitAssignments
);

[ApiController, Route("api/me"), Authorize]
public sealed class MobileSelfServiceController(ResidentDbContext db, IResidentService residents, IHttpClientFactory clients)
    : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct)
    {
        var resident = await db
            .Residents.AsNoTracking()
            .Include(x => x.Scopes)
            .SingleOrDefaultAsync(x => x.UserId == UserId() && x.IsActive, ct);
        if (resident is null)
            return NotFound(ApiResponse<object>.Fail("No resident profile exists."));
        var communities = await Communities(ct);
        var names = communities.ToDictionary(x => x.CommunityId);
        var scopes = resident
            .Scopes.Where(x => x.IsActive)
            .Select(x => new MobileScopeDto(
                x.Id,
                x.OrganizationId,
                names.GetValueOrDefault(x.CommunityId)?.OrganizationName ?? string.Empty,
                x.CommunityId,
                names.GetValueOrDefault(x.CommunityId)?.CommunityName ?? string.Empty,
                x.ApprovalStatusId,
                x.ApprovalStatusCode,
                x.RejectionReason,
                x.SubmittedAt,
                x.ApprovedAt,
                Actions(x)
            ))
            .ToArray();
        var profile = scopes.FirstOrDefault();
        if (profile is null)
            return NotFound(ApiResponse<object>.Fail("No active Community scope exists."));
        var profileDto = new ResidentDto(
            resident.Id,
            resident.UserId,
            resident.FirstName,
            resident.LastName,
            resident.Email,
            resident.Phone,
            resident.ResidentTypeId,
            profile.ScopeId,
            profile.OrganizationId,
            profile.CommunityId,
            profile.ApprovalStatusCode,
            resident.IsActive
        );
        var units = await (
            from a in db.ResidentUnitAssignments.AsNoTracking()
            join u in db.Units.AsNoTracking() on a.UnitId equals u.Id
            join b0 in db.Buildings.AsNoTracking() on u.BuildingId equals b0.Id into bg
            from b in bg.DefaultIfEmpty()
            join s in db.ResidentCommunityScopes.AsNoTracking() on a.ResidentScopeId equals s.Id
            where a.ResidentId == resident.Id && a.IsActive && s.IsActive
            select new
            {
                a,
                s,
                u,
                b,
            }
        ).ToListAsync(ct);
        var mapped = units
            .Select(x => new MobileUnitDto(
                x.a.Id,
                x.s.CommunityId,
                names.GetValueOrDefault(x.s.CommunityId)?.CommunityName ?? string.Empty,
                x.u.BuildingId,
                x.b == null ? null : x.b.Name,
                x.u.Id,
                x.u.UnitNumber,
                x.u.FloorNumber,
                x.a.RelationshipTypeId,
                x.a.IsPrimaryContact,
                x.a.StartDate,
                x.a.EndDate
            ))
            .ToArray();
        return Ok(ApiResponse<MobileOverviewDto>.Ok(new(profileDto, Permissions(), scopes, mapped)));
    }

    [HttpGet("available-communities")]
    public async Task<IActionResult> AvailableCommunities(
        [FromQuery] string? search,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        var items = await Communities(ct);
        var filtered = items
            .Where(x =>
                string.IsNullOrWhiteSpace(search)
                || x.CommunityName.Contains(search, StringComparison.OrdinalIgnoreCase)
                || x.OrganizationName.Contains(search, StringComparison.OrdinalIgnoreCase)
            )
            .ToArray();
        return Ok(
            ApiResponse<PagedResult<MobileCommunityDto>>.Ok(
                new()
                {
                    Items = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
                    TotalCount = filtered.Length,
                    Page = page,
                    PageSize = pageSize,
                }
            )
        );
    }

    [HttpPost("community-registrations"), Authorize(Policy = PermissionCodes.ResidentsCreate)]
    public async Task<IActionResult> Register(ResidentCreateRequest request, CancellationToken ct)
    {
        request.UserId = UserId();
        var result = await residents.CreateAsync(request, UserId(), ct);
        return result is null
            ? BadRequest(ApiResponse<ResidentDto>.Fail("Registration is invalid."))
            : StatusCode(201, ApiResponse<ResidentDto>.Ok(result));
    }

    [HttpPost("community-scopes/{scopeId:guid}/resubmit"), Authorize(Policy = PermissionCodes.ResidentsResubmit)]
    public async Task<IActionResult> Resubmit(Guid scopeId, CancellationToken ct)
    {
        var scope = await db
            .ResidentCommunityScopes.AsNoTracking()
            .Include(x => x.Resident)
            .SingleOrDefaultAsync(x => x.Id == scopeId && x.Resident.UserId == UserId() && x.IsActive, ct);
        if (scope is null)
            return NotFound();
        var ok = await residents.TransitionAsync(scope.ResidentId, scope.OrganizationId, scope.CommunityId, "RESUBMIT", null, UserId(), ct);
        return ok ? Ok(ApiResponse<object>.Ok(new { scopeId })) : Conflict(ApiResponse<object>.Fail("Registration cannot be resubmitted."));
    }

    private async Task<MobileCommunityDto[]> Communities(CancellationToken ct)
    {
        var client = clients.CreateClient("OrganizationApi");
        using var req = new HttpRequestMessage(HttpMethod.Get, "api/scope-access/me/communities");
        req.Headers.TryAddWithoutValidation("Authorization", Request.Headers.Authorization.ToString());
        using var response = await client.SendAsync(req, ct);
        if (!response.IsSuccessStatusCode)
            return [];
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
        // The Organization API returns camelCase JSON; web defaults make property matching case-insensitive.
        return json.RootElement.GetProperty("data").Deserialize<MobileCommunityDto[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? [];
    }

    private IReadOnlyCollection<string> Actions(dynamic scope) =>
        scope.ApprovalStatusCode == "REJECTED" && User.HasClaim("permission", PermissionCodes.ResidentsResubmit) ? ["RESUBMIT"] : [];

    private IReadOnlyCollection<string> Permissions() =>
        User.FindAll("permission").Select(x => x.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
