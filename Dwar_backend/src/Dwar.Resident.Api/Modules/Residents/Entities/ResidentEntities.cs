using Dwar.Resident.Api.Common;

namespace Dwar.Resident.Api.Modules.Residents.Entities;

public sealed class ResidentProfile : AuditableEntity
{
    public Guid? UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public Guid ResidentTypeId { get; set; }
    public ICollection<ResidentCommunityScope> Scopes { get; set; } = [];
}

public sealed class ResidentCommunityScope : AuditableEntity
{
    public Guid ResidentId { get; set; }
    public ResidentProfile Resident { get; set; } = null!;
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid ApprovalStatusId { get; set; }
    public string ApprovalStatusCode { get; set; } = "PENDING";
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }
    public string? RejectionReason { get; set; }
    public ICollection<ResidentUnitAssignment> Assignments { get; set; } = [];
}

public sealed class ResidentUnitAssignment : AuditableEntity
{
    public Guid ResidentScopeId { get; set; }
    public ResidentCommunityScope ResidentScope { get; set; } = null!;
    public Guid ResidentId { get; set; }
    public Guid UnitId { get; set; }
    public Guid RelationshipTypeId { get; set; }
    public bool IsPrimaryContact { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}
