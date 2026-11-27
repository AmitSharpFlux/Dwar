using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Dwar.Organization.Api.Common;
using Dwar.Organization.Api.Common.Authorization;
using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Memberships.Dtos;
using Dwar.Organization.Api.Modules.Memberships.Entities;
using Dwar.Organization.Api.Modules.Organizations.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Organization.Api.Modules.Memberships.Controllers;

[ApiController, Route("api/memberships"), Authorize]
public sealed class MembershipsController(OrganizationDbContext db, IHttpClientFactory clients) : ControllerBase
{
    [HttpGet("statuses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<object>>>> Statuses(CancellationToken ct) =>
        Ok(
            ApiResponse<IReadOnlyList<object>>.Ok(
                await db
                    .MembershipStatuses.AsNoTracking()
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .Select(x =>
                        (object)
                            new
                            {
                                id = x.Id,
                                code = x.Code,
                                name = x.Name,
                            }
                    )
                    .ToListAsync(ct)
            )
        );

    [HttpGet("organizations/{organizationId:guid}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MembershipDto>>>> List(Guid organizationId, CancellationToken ct)
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        var rows = await db
            .OrganizationMemberships.AsNoTracking()
            .Include(x => x.Status)
            .Where(x => x.OrganizationId == organizationId && x.IsActive)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new MembershipDto(
                x.Id,
                "Organization",
                x.OrganizationId,
                x.UserId,
                x.RoleId,
                x.StatusId,
                x.Status.Name,
                x.CreatedAt
            ))
            .ToListAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<MembershipDto>>.Ok(rows));
    }

    [HttpPost("organizations/{organizationId:guid}/direct")]
    public async Task<ActionResult<ApiResponse<MembershipDto>>> Direct(
        Guid organizationId,
        DirectMembershipRequest request,
        CancellationToken ct
    )
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        if (!await IdentityExists("users", request.UserId!.Value, ct) || !await IdentityExists("roles", request.RoleId!.Value, ct))
            return BadRequest(ApiResponse<MembershipDto>.Fail("Active user and role are required."));
        var active = await db.MembershipStatuses.SingleAsync(x => x.Code == "ACTIVE", ct);
        var item = await db
            .OrganizationMemberships.Include(x => x.Status)
            .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == request.UserId, ct);
        if (item is null)
        {
            item = new OrganizationMembership
            {
                OrganizationId = organizationId,
                UserId = request.UserId.Value,
                RoleId = request.RoleId.Value,
                StatusId = active.Id,
                CreatedBy = UserId(),
            };
            db.Add(item);
        }
        else
        {
            item.RoleId = request.RoleId.Value;
            item.StatusId = active.Id;
            item.IsActive = true;
            item.UpdatedAt = DateTimeOffset.UtcNow;
            item.UpdatedBy = UserId();
        }
        await db.SaveChangesAsync(ct);
        return Ok(
            ApiResponse<MembershipDto>.Ok(
                new(item.Id, "Organization", organizationId, item.UserId, item.RoleId, active.Id, active.Name, item.CreatedAt),
                "Membership assigned."
            )
        );
    }

    [HttpPost("organizations/{organizationId:guid}/communities/{communityId:guid}/direct")]
    public async Task<ActionResult<ApiResponse<MembershipDto>>> DirectCommunity(
        Guid organizationId,
        Guid communityId,
        DirectMembershipRequest request,
        CancellationToken ct
    )
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        if (!await db.Communities.AnyAsync(x => x.Id == communityId && x.OrganizationId == organizationId && x.IsActive, ct))
            return NotFound();
        var orgActive = await ActiveMembership(organizationId, request.UserId!.Value, ct);
        if (!orgActive)
            return BadRequest(ApiResponse<MembershipDto>.Fail("An active organization membership is required."));
        if (!await IdentityExists("roles", request.RoleId!.Value, ct))
            return BadRequest(ApiResponse<MembershipDto>.Fail("Active role is required."));
        var active = await db.MembershipStatuses.SingleAsync(x => x.Code == "ACTIVE", ct);
        var item = await db.CommunityMemberships.SingleOrDefaultAsync(x => x.CommunityId == communityId && x.UserId == request.UserId, ct);
        if (item is null)
        {
            item = new CommunityMembership
            {
                CommunityId = communityId,
                UserId = request.UserId.Value,
                RoleId = request.RoleId.Value,
                StatusId = active.Id,
                CreatedBy = UserId(),
            };
            db.Add(item);
        }
        else
        {
            item.RoleId = request.RoleId.Value;
            item.StatusId = active.Id;
            item.IsActive = true;
            item.UpdatedAt = DateTimeOffset.UtcNow;
            item.UpdatedBy = UserId();
        }
        await db.SaveChangesAsync(ct);
        return Ok(
            ApiResponse<MembershipDto>.Ok(
                new(item.Id, "Community", communityId, item.UserId, item.RoleId, active.Id, active.Name, item.CreatedAt),
                "Community membership assigned."
            )
        );
    }

    [HttpPut("organizations/{organizationId:guid}/{membershipId:guid}/status")]
    public async Task<IActionResult> ChangeStatus(
        Guid organizationId,
        Guid membershipId,
        MembershipStatusRequest request,
        CancellationToken ct
    )
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        var item = await db.OrganizationMemberships.SingleOrDefaultAsync(
            x => x.Id == membershipId && x.OrganizationId == organizationId && x.IsActive,
            ct
        );
        var status = await db.MembershipStatuses.SingleOrDefaultAsync(x => x.Id == request.StatusId && x.IsActive, ct);
        if (item is null || status is null)
            return NotFound();
        if (item.UserId == UserId() && status.Code != "ACTIVE")
            return Conflict(ApiResponse<object>.Fail("You cannot remove your own active tenant access."));
        item.StatusId = status.Id;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        item.UpdatedBy = UserId();
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { item.Id, status = status.Name }, "Membership status updated."));
    }

    [HttpPost("organizations/{organizationId:guid}/invitations")]
    public async Task<ActionResult<ApiResponse<InvitationCreatedDto>>> Invite(
        Guid organizationId,
        InvitationRequest request,
        CancellationToken ct
    )
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        if (!await IdentityExists("roles", request.RoleId!.Value, ct))
            return BadRequest(ApiResponse<InvitationCreatedDto>.Fail("Active role is required."));
        if (
            request.CommunityId is Guid communityId
            && !await db.Communities.AnyAsync(x => x.Id == communityId && x.OrganizationId == organizationId && x.IsActive, ct)
        )
            return BadRequest(ApiResponse<InvitationCreatedDto>.Fail("Community is outside the organization."));
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var invite = new MembershipInvitation
        {
            OrganizationId = organizationId,
            CommunityId = request.CommunityId,
            Email = request.Email.Trim().ToLowerInvariant(),
            RoleId = request.RoleId.Value,
            TokenHash = Hash(token),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(request.ExpiresInDays),
            CreatedBy = UserId(),
        };
        db.Add(invite);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<InvitationCreatedDto>.Ok(new(invite.Id, token, invite.ExpiresAt), "Invitation created."));
    }

    [HttpGet("organizations/{organizationId:guid}/invitations")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InvitationDto>>>> Invitations(Guid organizationId, CancellationToken ct)
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        var now = DateTimeOffset.UtcNow;
        var rows = await db
            .MembershipInvitations.AsNoTracking()
            .Where(x => x.OrganizationId == organizationId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(200)
            .ToListAsync(ct);
        var items = rows.Select(x => new InvitationDto(
                x.Id,
                x.Email,
                x.RoleId,
                x.CommunityId,
                x.AcceptedAt != null ? "Accepted"
                    : !x.IsActive ? "Revoked"
                    : x.ExpiresAt <= now ? "Expired"
                    : "Pending",
                x.ExpiresAt,
                x.AcceptedAt,
                x.CreatedAt
            ))
            .ToList();
        return Ok(ApiResponse<IReadOnlyList<InvitationDto>>.Ok(items));
    }

    [HttpDelete("organizations/{organizationId:guid}/invitations/{invitationId:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> RevokeInvitation(Guid organizationId, Guid invitationId, CancellationToken ct)
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        var invite = await db.MembershipInvitations.SingleOrDefaultAsync(
            x => x.Id == invitationId && x.OrganizationId == organizationId && x.IsActive && x.AcceptedAt == null,
            ct
        );
        if (invite is null)
            return NotFound(ApiResponse<object>.Fail("Pending invitation not found."));
        invite.IsActive = false;
        invite.UpdatedAt = DateTimeOffset.UtcNow;
        invite.UpdatedBy = UserId();
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { invite.Id }, "Invitation revoked."));
    }

    /// <summary>Issues a new token (the old one stops working) and restarts the expiry. Only token hashes are stored, so this is
    /// the way to get a shareable link again.</summary>
    [HttpPost("organizations/{organizationId:guid}/invitations/{invitationId:guid}/regenerate")]
    public async Task<ActionResult<ApiResponse<InvitationCreatedDto>>> RegenerateInvitation(
        Guid organizationId,
        Guid invitationId,
        [FromQuery, Range(1, 30)] int expiresInDays = 7,
        CancellationToken ct = default
    )
    {
        if (!await CanManage(organizationId, ct))
            return Forbid();
        var invite = await db.MembershipInvitations.SingleOrDefaultAsync(
            x => x.Id == invitationId && x.OrganizationId == organizationId && x.IsActive && x.AcceptedAt == null,
            ct
        );
        if (invite is null)
            return NotFound(ApiResponse<InvitationCreatedDto>.Fail("Pending invitation not found."));
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        invite.TokenHash = Hash(token);
        invite.ExpiresAt = DateTimeOffset.UtcNow.AddDays(expiresInDays);
        invite.UpdatedAt = DateTimeOffset.UtcNow;
        invite.UpdatedBy = UserId();
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<InvitationCreatedDto>.Ok(new(invite.Id, token, invite.ExpiresAt), "New invitation link created."));
    }

    [HttpPost("invitations/accept")]
    public async Task<IActionResult> Accept(AcceptInvitationRequest request, CancellationToken ct)
    {
        var invite = await db.MembershipInvitations.SingleOrDefaultAsync(
            x => x.TokenHash == Hash(request.Token) && x.IsActive && x.AcceptedAt == null,
            ct
        );
        if (invite is null || invite.ExpiresAt <= DateTimeOffset.UtcNow)
            return BadRequest(ApiResponse<object>.Fail("Invitation is invalid or expired."));
        var user = UserId();
        var active = await db.MembershipStatuses.SingleAsync(x => x.Code == "ACTIVE", ct);
        var org = await db.OrganizationMemberships.SingleOrDefaultAsync(
            x => x.OrganizationId == invite.OrganizationId && x.UserId == user,
            ct
        );
        if (org is null)
        {
            org = new OrganizationMembership
            {
                OrganizationId = invite.OrganizationId,
                UserId = user,
                RoleId = invite.RoleId,
                StatusId = active.Id,
                CreatedBy = user,
            };
            db.Add(org);
        }
        else
        {
            org.RoleId = invite.RoleId;
            org.StatusId = active.Id;
            org.IsActive = true;
        }
        if (invite.CommunityId is Guid community)
        {
            var cm = await db.CommunityMemberships.SingleOrDefaultAsync(x => x.CommunityId == community && x.UserId == user, ct);
            if (cm is null)
                db.Add(
                    new CommunityMembership
                    {
                        CommunityId = community,
                        UserId = user,
                        RoleId = invite.RoleId,
                        StatusId = active.Id,
                        CreatedBy = user,
                    }
                );
            else
            {
                cm.RoleId = invite.RoleId;
                cm.StatusId = active.Id;
                cm.IsActive = true;
            }
        }
        invite.AcceptedAt = DateTimeOffset.UtcNow;
        invite.IsActive = false;
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { invite.Id }, "Invitation accepted."));
    }

    private Guid UserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
            ? id
            : throw new UnauthorizedAccessException();

    private Task<bool> ActiveMembership(Guid org, Guid user, CancellationToken ct) =>
        db.OrganizationMemberships.AnyAsync(
            x =>
                x.OrganizationId == org
                && x.UserId == user
                && x.IsActive
                && x.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002"),
            ct
        );

    private async Task<bool> CanManage(Guid org, CancellationToken ct)
    {
        var membership = await db
            .OrganizationMemberships.AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.OrganizationId == org
                    && x.UserId == UserId()
                    && x.IsActive
                    && x.StatusId == Guid.Parse("40000000-0000-0000-0000-000000000002"),
                ct
            );
        if (membership is null)
            return false;
        var client = clients.CreateClient("IdentityApi");
        using var message = new HttpRequestMessage(HttpMethod.Get, $"api/roles/{membership.RoleId}/permission-codes");
        if (Request.Headers.TryGetValue("Authorization", out var auth))
            message.Headers.TryAddWithoutValidation("Authorization", auth.ToString());
        using var response = await client.SendAsync(message, ct);
        if (!response.IsSuccessStatusCode)
            return false;
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
        return json
            .RootElement.GetProperty("data")
            .EnumerateArray()
            .Any(x => x.GetProperty("code").GetString() == PermissionCodes.OrganizationsUpdate);
    }

    private async Task<bool> IdentityExists(string resource, Guid id, CancellationToken ct)
    {
        var client = clients.CreateClient("IdentityApi");
        using var message = new HttpRequestMessage(HttpMethod.Get, $"api/{resource}/{id}");
        if (Request.Headers.TryGetValue("Authorization", out var auth))
            message.Headers.TryAddWithoutValidation("Authorization", auth.ToString());
        using var response = await client.SendAsync(message, ct);
        return response.IsSuccessStatusCode;
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
