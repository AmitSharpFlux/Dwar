package com.dwar.app.core.network

// Shared envelope and paging contracts — identical to the backend ApiResponse<T> / PagedResult<T>.
data class ApiResponse<T>(
    val success: Boolean,
    val data: T?,
    val message: String?,
    val errors: List<String>?,
)

data class PagedResult<T>(
    val items: List<T>,
    val totalCount: Int,
    val page: Int,
    val pageSize: Int,
)

// Identity
data class LoginRequest(val email: String, val password: String)
data class LoginResponse(val token: String, val expiresAt: String)
data class CurrentUser(
    val id: String,
    val email: String,
    val roles: List<String>,
    val permissions: List<String>,
)

// MasterData generic dropdown
data class DropdownItem(val value: String, val label: String)

// Resident self-service (/api/resident/me/*)
data class MobileCommunity(
    val organizationId: String,
    val organizationName: String,
    val communityId: String,
    val communityName: String,
)

data class ResidentRegistrationRequest(
    val organizationId: String,
    val communityId: String,
    val firstName: String,
    val lastName: String,
    val email: String?,
    val phone: String?,
    val residentTypeId: String,
)

/** Mirrors backend ResidentDto. */
data class ResidentProfile(
    val id: String,
    val firstName: String,
    val lastName: String,
    val email: String?,
    val phone: String?,
    val residentTypeId: String,
    val approvalStatus: String,
)

data class CommunityScope(
    val scopeId: String,
    val organizationId: String,
    val organizationName: String,
    val communityId: String,
    val communityName: String,
    val approvalStatusCode: String,
    val rejectionReason: String?,
    val submittedAt: String?,
    val approvedAt: String?,
    val allowedActions: List<String>,
)

data class UnitAssignment(
    val assignmentId: String,
    val communityId: String,
    val communityName: String,
    val buildingName: String?,
    val unitNumber: String,
    val floorNumber: String?,
    val isPrimaryContact: Boolean,
    val startDate: String,
)

data class ResidentOverview(
    val profile: ResidentProfile,
    val permissions: List<String>,
    val communityScopes: List<CommunityScope>,
    val unitAssignments: List<UnitAssignment>,
)
