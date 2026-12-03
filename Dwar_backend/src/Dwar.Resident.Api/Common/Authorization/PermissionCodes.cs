namespace Dwar.Resident.Api.Common.Authorization;

public static class PermissionCodes
{
    public const string BuildingsView = "BUILDINGS_VIEW";
    public const string BuildingsCreate = "BUILDINGS_CREATE";
    public const string BuildingsUpdate = "BUILDINGS_UPDATE";
    public const string BuildingsDeactivate = "BUILDINGS_DEACTIVATE";
    public const string UnitsView = "UNITS_VIEW";
    public const string UnitsCreate = "UNITS_CREATE";
    public const string UnitsUpdate = "UNITS_UPDATE";
    public const string UnitsDeactivate = "UNITS_DEACTIVATE";
    public const string ResidentsView = "RESIDENTS_VIEW";
    public const string ResidentsViewContact = "RESIDENTS_VIEW_CONTACT";
    public const string ResidentsCreate = "RESIDENTS_CREATE";
    public const string ResidentsUpdate = "RESIDENTS_UPDATE";
    public const string ResidentsDeactivate = "RESIDENTS_DEACTIVATE";
    public const string ResidentsReactivate = "RESIDENTS_REACTIVATE";
    public const string ResidentsResubmit = "RESIDENTS_RESUBMIT";
    public const string ResidentsAssignUnit = "RESIDENTS_ASSIGN_UNIT";
    public const string ResidentsRemoveUnit = "RESIDENTS_REMOVE_UNIT";
    public const string ResidentsApprove = "RESIDENTS_APPROVE";
    public const string ResidentsReject = "RESIDENTS_REJECT";
    public const string ResidentReportsView = "RESIDENT_REPORTS_VIEW";

    /// <summary>Work the gate: log visitors, verify codes, check people in and out, handle alerts (security guards).</summary>
    public const string GateEntryManage = "GATE_ENTRY_MANAGE";

    /// <summary>View gate records: visitor log, passes, daily help, attendance, vehicles, alerts (managers).</summary>
    public const string GateLogsView = "GATE_LOGS_VIEW";

    /// <summary>Register, edit and deactivate daily help for any flat in the community.</summary>
    public const string DailyHelpManage = "DAILY_HELP_MANAGE";

    /// <summary>See every helpdesk ticket of the community (read only).</summary>
    public const string HelpdeskView = "HELPDESK_VIEW";

    /// <summary>Run the helpdesk: raise tickets for any flat or common area, assign staff, change status and priority.</summary>
    public const string HelpdeskManage = "HELPDESK_MANAGE";

    /// <summary>Work on helpdesk tickets assigned to you (maintenance staff): reply, add notes, update status.</summary>
    public const string HelpdeskWork = "HELPDESK_WORK";

    /// <summary>See maintenance bills, payments and dues of the community.</summary>
    public const string BillingView = "BILLING_VIEW";

    /// <summary>Billing settings, generate and cancel bills, record and void payments, waive late fees.</summary>
    public const string BillingManage = "BILLING_MANAGE";
}
