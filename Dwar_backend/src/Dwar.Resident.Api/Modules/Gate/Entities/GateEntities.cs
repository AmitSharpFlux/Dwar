using Dwar.Resident.Api.Common;

namespace Dwar.Resident.Api.Modules.Gate.Entities;

/// <summary>Kinds of visitor the gate handles. Fixed workflow codes (like approval statuses), not lookup data.</summary>
public static class VisitorTypes
{
    public const string Guest = "GUEST";
    public const string Delivery = "DELIVERY";
    public const string Cab = "CAB";
    public const string Service = "SERVICE";
    public static readonly IReadOnlySet<string> All = new HashSet<string> { Guest, Delivery, Cab, Service };
}

public static class VisitStatuses
{
    /// <summary>Walk-in waiting for a resident of the flat to approve or deny.</summary>
    public const string PendingApproval = "PENDING_APPROVAL";
    public const string Approved = "APPROVED";
    public const string Denied = "DENIED";

    /// <summary>Nobody answered in time; the guard follows the society protocol (deny unless confirmed by phone).</summary>
    public const string Expired = "EXPIRED";
    public const string CheckedIn = "CHECKED_IN";
    public const string CheckedOut = "CHECKED_OUT";

    /// <summary>A delivery left at the gate, waiting to be collected with its collection code.</summary>
    public const string AtGate = "AT_GATE";
    public const string Collected = "COLLECTED";
}

public static class VisitSources
{
    public const string WalkIn = "WALK_IN";
    public const string PreApproved = "PRE_APPROVED";
}

/// <summary>One visitor (or group) at the gate for one flat, from arrival to exit.</summary>
public sealed class GateVisit : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid UnitId { get; set; }
    public string VisitorType { get; set; } = VisitorTypes.Guest;
    public string VisitorName { get; set; } = string.Empty;
    public string? VisitorPhone { get; set; }
    public string? Company { get; set; }
    public string? VehicleNumber { get; set; }
    public int GuestCount { get; set; } = 1;
    public string Status { get; set; } = VisitStatuses.PendingApproval;
    public string Source { get; set; } = VisitSources.WalkIn;
    public Guid? PassId { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public Guid? DecidedBy { get; set; }
    public string? DecisionNote { get; set; }
    public DateTimeOffset? CheckedInAt { get; set; }
    public Guid? CheckedInBy { get; set; }
    public DateTimeOffset? CheckedOutAt { get; set; }
    public Guid? CheckedOutBy { get; set; }
    public string? CollectionCode { get; set; }
    public DateTimeOffset? CollectedAt { get; set; }
    public Guid? CollectedBy { get; set; }
    public string? GateNote { get; set; }

    /// <summary>Photo the guard took of the visitor (a stored file).</summary>
    public Guid? PhotoFileId { get; set; }

    /// <summary>Changes on every update so two residents (or a resident and a guard) cannot decide the same visit at once.</summary>
    public Guid Version { get; set; } = Guid.NewGuid();
}

public static class PassStatuses
{
    public const string Active = "ACTIVE";
    public const string Cancelled = "CANCELLED";

    // Shown to users but never stored: derived from dates and entry counts.
    public const string Upcoming = "UPCOMING";
    public const string Expired = "EXPIRED";
    public const string Used = "USED";
}

/// <summary>A resident's pre-approval: the visitor shows the 6-digit code at the gate and walks in without a call.</summary>
public sealed class GatePass : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid UnitId { get; set; }
    public string VisitorType { get; set; } = VisitorTypes.Guest;
    public string VisitorName { get; set; } = string.Empty;
    public string? VisitorPhone { get; set; }
    public string? Company { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset ValidFrom { get; set; }
    public DateTimeOffset ValidUntil { get; set; }
    public int MaxEntries { get; set; } = 1;
    public int UsedEntries { get; set; }
    public string Status { get; set; } = PassStatuses.Active;
    public Guid Version { get; set; } = Guid.NewGuid();
}

public static class DailyHelpCategories
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>
    {
        "MAID",
        "COOK",
        "DRIVER",
        "NANNY",
        "CAR_CLEANER",
        "GARDENER",
        "LAUNDRY",
        "OTHER",
    };
}

/// <summary>Domestic staff who visit regularly (maid, cook, driver…). One record per person per community, linked to the flats they work for.</summary>
public sealed class DailyHelp : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Category { get; set; } = "OTHER";
    public string Passcode { get; set; } = string.Empty;

    /// <summary>Photo so guards and residents can recognise them (a stored file).</summary>
    public Guid? PhotoFileId { get; set; }
    public ICollection<DailyHelpUnit> Units { get; set; } = [];
}

public sealed class DailyHelpUnit : AuditableEntity
{
    public Guid DailyHelpId { get; set; }
    public DailyHelp DailyHelp { get; set; } = null!;
    public Guid UnitId { get; set; }
}

public sealed class DailyHelpAttendance : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid DailyHelpId { get; set; }
    public DateTimeOffset CheckedInAt { get; set; }
    public Guid CheckedInBy { get; set; }
    public DateTimeOffset? CheckedOutAt { get; set; }
    public Guid? CheckedOutBy { get; set; }
}

public static class VehicleTypes
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "CAR", "BIKE", "OTHER" };
}

/// <summary>A resident's vehicle, so guards can find the flat from a number plate.</summary>
public sealed class ResidentVehicle : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid UnitId { get; set; }
    public string RegistrationNumber { get; set; } = string.Empty;
    public string VehicleType { get; set; } = "CAR";
    public string? Description { get; set; }
}

public static class AlertTypes
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "SOS", "MEDICAL", "FIRE", "SECURITY", "OTHER" };
}

public static class AlertStatuses
{
    public const string Open = "OPEN";
    public const string Acknowledged = "ACKNOWLEDGED";
    public const string Resolved = "RESOLVED";
}

/// <summary>An emergency raised by a resident (panic button). Guards see it at the gate until it is resolved.</summary>
public sealed class GateAlert : AuditableEntity
{
    public Guid OrganizationId { get; set; }
    public Guid CommunityId { get; set; }
    public Guid? UnitId { get; set; }
    public string AlertType { get; set; } = "SOS";
    public string? Message { get; set; }
    public string Status { get; set; } = AlertStatuses.Open;
    public DateTimeOffset RaisedAt { get; set; }
    public DateTimeOffset? AcknowledgedAt { get; set; }
    public Guid? AcknowledgedBy { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedBy { get; set; }
}
