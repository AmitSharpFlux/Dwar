using System.ComponentModel.DataAnnotations;

namespace Dwar.Resident.Api.Modules.Residents.Dtos;

public sealed record ResidentDto(
    Guid Id,
    Guid? UserId,
    string FirstName,
    string LastName,
    string? Email,
    string? Phone,
    Guid ResidentTypeId,
    Guid ScopeId,
    Guid OrganizationId,
    Guid CommunityId,
    string ApprovalStatus,
    bool IsActive
);

public sealed class ResidentCreateRequest
{
    [Required]
    public Guid? OrganizationId { get; set; }

    [Required]
    public Guid? CommunityId { get; set; }
    public Guid? UserId { get; set; }

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(320)]
    public string? Email { get; set; }

    [RegularExpression(@"^\+[1-9]\d{7,14}$"), MaxLength(32)]
    public string? Phone { get; set; }

    [Required]
    public Guid? ResidentTypeId { get; set; }
}

public sealed class ResidentUpdateRequest
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(320)]
    public string? Email { get; set; }

    [RegularExpression(@"^\+[1-9]\d{7,14}$"), MaxLength(32)]
    public string? Phone { get; set; }

    [Required]
    public Guid? ResidentTypeId { get; set; }
}

public sealed class RejectResidentRequest
{
    [Required, MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record AssignmentDto(
    Guid Id,
    Guid ResidentId,
    Guid UnitId,
    Guid RelationshipTypeId,
    bool IsPrimaryContact,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool IsActive
);

public sealed class AssignmentRequest
{
    [Required]
    public Guid? UnitId { get; set; }

    [Required]
    public Guid? RelationshipTypeId { get; set; }
    public bool IsPrimaryContact { get; set; }

    [Required]
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}
