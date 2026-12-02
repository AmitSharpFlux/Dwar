using System.ComponentModel.DataAnnotations;

namespace Dwar.Resident.Api.Modules.Gate.Dtos;

public sealed record GateUnitDto(
    Guid UnitId,
    Guid CommunityId,
    Guid OrganizationId,
    string UnitNumber,
    string? BuildingName,
    string Label,
    int AppResidents
);

public sealed record GateVisitDto(
    Guid Id,
    Guid OrganizationId,
    Guid CommunityId,
    Guid UnitId,
    string UnitLabel,
    string VisitorType,
    string VisitorName,
    string? VisitorPhone,
    string? Company,
    string? VehicleNumber,
    int GuestCount,
    string Status,
    string Source,
    Guid? PassId,
    DateTimeOffset RequestedAt,
    DateTimeOffset? DecidedAt,
    string? DecisionNote,
    DateTimeOffset? CheckedInAt,
    DateTimeOffset? CheckedOutAt,
    string? CollectionCode,
    DateTimeOffset? CollectedAt,
    string? GateNote,
    bool Overstaying,
    int ResidentsNotified,
    string? PhotoUrl = null
);

public sealed record GatePassDto(
    Guid Id,
    Guid OrganizationId,
    Guid CommunityId,
    Guid UnitId,
    string UnitLabel,
    string VisitorType,
    string VisitorName,
    string? VisitorPhone,
    string? Company,
    string Code,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidUntil,
    int MaxEntries,
    int UsedEntries,
    string Status
);

public sealed record DailyHelpDto(
    Guid Id,
    Guid OrganizationId,
    Guid CommunityId,
    string Name,
    string? Phone,
    string Category,
    string Passcode,
    IReadOnlyCollection<GateUnitRefDto> Units,
    bool IsInside,
    DateTimeOffset? LastCheckIn,
    bool IsActive,
    string? PhotoUrl = null
);

public sealed record GateUnitRefDto(Guid UnitId, string Label);

public sealed record AttendanceDto(
    Guid Id,
    Guid DailyHelpId,
    string DailyHelpName,
    string Category,
    DateTimeOffset CheckedInAt,
    DateTimeOffset? CheckedOutAt
);

public sealed record VehicleDto(Guid Id, Guid UnitId, string UnitLabel, string RegistrationNumber, string VehicleType, string? Description);

public sealed record GateAlertDto(
    Guid Id,
    Guid OrganizationId,
    Guid CommunityId,
    Guid? UnitId,
    string? UnitLabel,
    string AlertType,
    string? Message,
    string Status,
    DateTimeOffset RaisedAt,
    DateTimeOffset? AcknowledgedAt,
    DateTimeOffset? ResolvedAt
);

public sealed record NotificationDto(
    Guid Id,
    string EventCode,
    string Title,
    string Message,
    string RelatedEntityType,
    Guid RelatedEntityId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt
);

/// <summary>Result of a guard typing a 6-digit code: what it belongs to.</summary>
public sealed record CodeMatchDto(string Kind, GatePassDto? Pass, DailyHelpDto? DailyHelp, GateVisitDto? Parcel);

public sealed record GateCommunityDto(Guid OrganizationId, string OrganizationName, Guid CommunityId, string CommunityName);

public abstract class CommunityScopedRequest
{
    [Required]
    public Guid? OrganizationId { get; set; }

    [Required]
    public Guid? CommunityId { get; set; }
}

public sealed class WalkInRequest : CommunityScopedRequest
{
    [Required]
    public Guid? UnitId { get; set; }

    [Required, StringLength(30)]
    public string VisitorType { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string VisitorName { get; set; } = string.Empty;

    [StringLength(16), RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Enter a valid phone number.")]
    public string? VisitorPhone { get; set; }

    [StringLength(100)]
    public string? Company { get; set; }

    [StringLength(20)]
    public string? VehicleNumber { get; set; }

    [Range(1, 50)]
    public int GuestCount { get; set; } = 1;

    /// <summary>Delivery only: leave the parcel at the gate instead of asking for entry.</summary>
    public bool LeaveAtGate { get; set; }

    /// <summary>Optional photo of the visitor: the id from POST api/files (purpose VISITOR_PHOTO).</summary>
    public Guid? PhotoFileId { get; set; }
}

public sealed class CheckInRequest : CommunityScopedRequest
{
    /// <summary>The resident confirmed on a phone call (for visits still pending or expired).</summary>
    public bool ConfirmedByPhone { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public sealed class PassCheckInRequest : CommunityScopedRequest
{
    [Range(1, 50)]
    public int GuestCount { get; set; } = 1;

    [StringLength(20)]
    public string? VehicleNumber { get; set; }
}

public sealed class CodeRequest : CommunityScopedRequest
{
    [Required, RegularExpression("^[0-9]{6}$", ErrorMessage = "Enter the 6-digit code.")]
    public string Code { get; set; } = string.Empty;
}

public sealed class CommunityOnlyRequest : CommunityScopedRequest { }

public sealed class DecisionRequest
{
    [StringLength(500)]
    public string? Reason { get; set; }
}

public sealed class PassRequest
{
    [Required]
    public Guid? UnitId { get; set; }

    [Required, StringLength(30)]
    public string VisitorType { get; set; } = "GUEST";

    [Required, StringLength(100, MinimumLength = 1)]
    public string VisitorName { get; set; } = string.Empty;

    [StringLength(16), RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Enter a valid phone number.")]
    public string? VisitorPhone { get; set; }

    [StringLength(100)]
    public string? Company { get; set; }

    [Required]
    public DateTimeOffset? ValidFrom { get; set; }

    [Required]
    public DateTimeOffset? ValidUntil { get; set; }

    [Range(1, 100)]
    public int MaxEntries { get; set; } = 1;
}

public sealed class DailyHelpRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(16), RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; set; }

    [Required, StringLength(30)]
    public string Category { get; set; } = "OTHER";
}

public sealed class MyDailyHelpRequest
{
    [Required]
    public Guid? UnitId { get; set; }

    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(16), RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; set; }

    [Required, StringLength(30)]
    public string Category { get; set; } = "OTHER";

    /// <summary>New photo: the id from POST api/files (purpose DAILY_HELP_PHOTO). Leave empty to keep the current one.</summary>
    public Guid? PhotoFileId { get; set; }

    /// <summary>Remove the current photo.</summary>
    public bool RemovePhoto { get; set; }
}

public sealed class AdminDailyHelpRequest : CommunityScopedRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(16), RegularExpression(@"^\+?[0-9]{7,15}$", ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; set; }

    [Required, StringLength(30)]
    public string Category { get; set; } = "OTHER";

    [MaxLength(20)]
    public List<Guid> UnitIds { get; set; } = [];

    /// <summary>New photo: the id from POST api/files (purpose DAILY_HELP_PHOTO). Leave empty to keep the current one.</summary>
    public Guid? PhotoFileId { get; set; }

    /// <summary>Remove the current photo.</summary>
    public bool RemovePhoto { get; set; }
}

public sealed class VehicleRequest
{
    [Required]
    public Guid? UnitId { get; set; }

    [Required, StringLength(20, MinimumLength = 2)]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string VehicleType { get; set; } = "CAR";

    [StringLength(100)]
    public string? Description { get; set; }
}

public sealed class AlertRequest
{
    public Guid? UnitId { get; set; }

    [Required, StringLength(30)]
    public string AlertType { get; set; } = "SOS";

    [StringLength(500)]
    public string? Message { get; set; }
}
