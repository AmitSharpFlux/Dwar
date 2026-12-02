package com.dwar.app.core.network

// Gate & visitors (/api/resident/gate/* for guards, /api/resident/me/gate/* for residents). Mirrors the backend Gate DTOs.

data class GateCommunity(
    val organizationId: String,
    val organizationName: String,
    val communityId: String,
    val communityName: String,
)

data class GateUnit(
    val unitId: String,
    val communityId: String,
    val organizationId: String,
    val unitNumber: String,
    val buildingName: String?,
    val label: String,
    val appResidents: Int,
)

data class GateVisit(
    val id: String,
    val unitId: String,
    val unitLabel: String,
    val visitorType: String,
    val visitorName: String,
    val visitorPhone: String?,
    val company: String?,
    val vehicleNumber: String?,
    val guestCount: Int,
    val status: String,
    val source: String,
    val requestedAt: String,
    val decidedAt: String?,
    val decisionNote: String?,
    val checkedInAt: String?,
    val checkedOutAt: String?,
    val collectionCode: String?,
    val collectedAt: String?,
    val overstaying: Boolean,
    val residentsNotified: Int,
    /** Signed link to the photo the guard took. */
    val photoUrl: String? = null,
)

data class GatePass(
    val id: String,
    val unitId: String,
    val unitLabel: String,
    val visitorType: String,
    val visitorName: String,
    val visitorPhone: String?,
    val company: String?,
    val code: String,
    val validFrom: String,
    val validUntil: String,
    val maxEntries: Int,
    val usedEntries: Int,
    val status: String,
)

data class GateUnitRef(val unitId: String, val label: String)

data class DailyHelp(
    val id: String,
    val name: String,
    val phone: String?,
    val category: String,
    val passcode: String,
    val units: List<GateUnitRef>,
    val isInside: Boolean,
    val lastCheckIn: String?,
    val isActive: Boolean,
    val photoUrl: String? = null,
)

data class HelpToggle(val item: DailyHelp, val action: String)

data class Attendance(
    val id: String,
    val dailyHelpId: String,
    val dailyHelpName: String,
    val category: String,
    val checkedInAt: String,
    val checkedOutAt: String?,
)

data class Vehicle(
    val id: String,
    val unitId: String,
    val unitLabel: String,
    val registrationNumber: String,
    val vehicleType: String,
    val description: String?,
)

data class GateAlert(
    val id: String,
    val unitId: String?,
    val unitLabel: String?,
    val alertType: String,
    val message: String?,
    val status: String,
    val raisedAt: String,
    val acknowledgedAt: String?,
    val resolvedAt: String?,
)

data class CodeMatch(val kind: String, val pass: GatePass?, val dailyHelp: DailyHelp?, val parcel: GateVisit?)

data class AppNotification(
    val id: String,
    val eventCode: String,
    val title: String,
    val message: String,
    val relatedEntityType: String,
    val relatedEntityId: String,
    val createdAt: String,
    val readAt: String?,
)

data class UnreadCount(val count: Int)

// ----- requests -----

data class ScopeRequest(val organizationId: String, val communityId: String)

data class WalkInRequest(
    val organizationId: String,
    val communityId: String,
    val unitId: String,
    val visitorType: String,
    val visitorName: String,
    val visitorPhone: String?,
    val company: String?,
    val vehicleNumber: String?,
    val guestCount: Int,
    val leaveAtGate: Boolean,
    /** Upload id of the visitor photo (purpose VISITOR_PHOTO). */
    val photoFileId: String? = null,
)

data class CheckInRequest(val organizationId: String, val communityId: String, val confirmedByPhone: Boolean = false)

data class PassCheckInRequest(val organizationId: String, val communityId: String, val guestCount: Int = 1)

data class CodeRequest(val organizationId: String, val communityId: String, val code: String)

data class DecisionRequest(val reason: String?)

data class PassRequest(
    val unitId: String,
    val visitorType: String,
    val visitorName: String,
    val visitorPhone: String?,
    val company: String?,
    val validFrom: String,
    val validUntil: String,
    val maxEntries: Int,
)

data class MyDailyHelpRequest(
    val unitId: String,
    val name: String,
    val phone: String?,
    val category: String,
    val photoFileId: String? = null,
)

data class VehicleRequest(val unitId: String, val registrationNumber: String, val vehicleType: String, val description: String?)

data class DeviceRequest(val token: String, val platform: String, val language: String)

data class DeviceTokenRequest(val token: String)

data class AlertRequest(val unitId: String?, val alertType: String, val message: String?)
