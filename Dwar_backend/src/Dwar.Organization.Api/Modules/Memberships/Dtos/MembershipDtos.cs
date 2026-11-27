using System.ComponentModel.DataAnnotations;

namespace Dwar.Organization.Api.Modules.Memberships.Dtos;

public sealed record MembershipDto(
    Guid Id,
    string ScopeType,
    Guid ScopeId,
    Guid UserId,
    Guid RoleId,
    Guid StatusId,
    string Status,
    DateTimeOffset CreatedAt
);

public sealed class DirectMembershipRequest
{
    [Required]
    public Guid? UserId { get; set; }

    [Required]
    public Guid? RoleId { get; set; }
    public Guid? CommunityId { get; set; }
}

public sealed class MembershipStatusRequest
{
    [Required]
    public Guid? StatusId { get; set; }
}

public sealed class InvitationRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public Guid? RoleId { get; set; }
    public Guid? CommunityId { get; set; }

    [Range(1, 30)]
    public int ExpiresInDays { get; set; } = 7;
}

public sealed class AcceptInvitationRequest
{
    [Required]
    public string Token { get; set; } = string.Empty;
}

public sealed record InvitationCreatedDto(Guid Id, string Token, DateTimeOffset ExpiresAt);

public sealed record InvitationDto(
    Guid Id,
    string Email,
    Guid RoleId,
    Guid? CommunityId,
    string Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? AcceptedAt,
    DateTimeOffset CreatedAt
);
