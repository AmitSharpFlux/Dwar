package com.dwar.app.core.network

// Helpdesk (/api/resident/me/helpdesk/*). Mirrors the backend Helpdesk DTOs.

data class Ticket(
    val id: String,
    val number: Int,
    val unitId: String?,
    val unitLabel: String,
    val isCommonArea: Boolean,
    val category: String,
    val title: String,
    val priority: String,
    val status: String,
    val raisedByName: String,
    val createdAt: String,
    val dueAt: String,
    val overdue: Boolean,
    val resolvedAt: String?,
    val closedAt: String?,
    val reopenCount: Int,
    val rating: Int?,
    val ratingComment: String?,
    val lastActivityAt: String,
)

data class TicketAttachment(val id: String, val fileName: String, val contentType: String, val sizeBytes: Long, val url: String)

data class TicketUpdate(
    val id: String,
    val kind: String,
    val authorName: String,
    val byStaff: Boolean,
    val body: String?,
    val fromValue: String?,
    val toValue: String?,
    val createdAt: String,
    val attachments: List<TicketAttachment> = emptyList(),
)

data class TicketActions(
    val canComment: Boolean,
    val canCancel: Boolean,
    val canConfirm: Boolean,
    val canReopen: Boolean,
    val canRate: Boolean,
)

data class TicketDetail(
    val ticket: Ticket,
    val description: String,
    val attachments: List<TicketAttachment>,
    val updates: List<TicketUpdate>,
    val actions: TicketActions,
)

data class MyTicketRequest(
    val unitId: String,
    val isCommonArea: Boolean,
    val category: String,
    val title: String,
    val description: String,
    val urgent: Boolean,
    val attachmentFileIds: List<String>,
)

data class TicketCommentRequest(val body: String, val attachmentFileIds: List<String>)

data class ReasonRequest(val reason: String)

data class RatingRequest(val rating: Int, val comment: String?)

object TicketLabels {
    val categories = listOf(
        "PLUMBING", "ELECTRICAL", "CARPENTRY", "LIFT", "WATER_SUPPLY", "CLEANING",
        "PEST_CONTROL", "SECURITY", "PARKING", "NOISE", "COMMON_AREA", "OTHER",
    )

    /** English labels, translated with tr(). */
    fun category(code: String) = when (code) {
        "PLUMBING" -> "Plumbing"
        "ELECTRICAL" -> "Electrical"
        "CARPENTRY" -> "Carpentry"
        "LIFT" -> "Lift"
        "WATER_SUPPLY" -> "Water supply"
        "CLEANING" -> "Cleaning"
        "PEST_CONTROL" -> "Pest control"
        "SECURITY" -> "Security"
        "PARKING" -> "Parking"
        "NOISE" -> "Noise"
        "COMMON_AREA" -> "Common area"
        else -> "Other"
    }

    fun status(code: String) = when (code) {
        "IN_PROGRESS" -> "In progress"
        "ON_HOLD" -> "On hold"
        "RESOLVED" -> "Resolved"
        "CLOSED" -> "Closed"
        "CANCELLED" -> "Cancelled"
        else -> "Open"
    }

    fun priority(code: String) = when (code) {
        "URGENT" -> "Urgent"
        "HIGH" -> "High"
        "LOW" -> "Low"
        else -> "Normal"
    }
}
