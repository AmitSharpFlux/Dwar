package com.dwar.app.feature.helpdesk.viewmodel

import android.net.Uri
import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.FilePurposes
import com.dwar.app.core.network.GateUnit
import com.dwar.app.core.network.MyTicketRequest
import com.dwar.app.core.network.Ticket
import com.dwar.app.core.network.TicketDetail
import com.dwar.app.core.network.userMessage
import com.dwar.app.feature.files.FilesRepository
import com.dwar.app.feature.files.NoFiles
import com.dwar.app.feature.gate.data.GateRepository
import com.dwar.app.feature.gate.viewmodel.PagedListViewModel
import com.dwar.app.feature.helpdesk.data.HelpdeskRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

const val MAX_ATTACHMENTS = 5

/** A photo or PDF picked for a ticket or reply: shown at once, uploaded in the background. */
data class AttachmentDraft(val uri: Uri, val fileId: String? = null, val isPdf: Boolean = false) {
    val uploading get() = fileId == null
}

/** Uploads drafts as they are picked; [onError] gets the English message when one fails (and the draft is dropped). */
class AttachmentUploads(
    private val scope: CoroutineScope,
    private val files: FilesRepository,
    private val onError: (String) -> Unit,
) {
    private val mutable = MutableStateFlow<List<AttachmentDraft>>(emptyList())
    val drafts: StateFlow<List<AttachmentDraft>> = mutable.asStateFlow()

    val uploading get() = mutable.value.any { it.uploading }
    val fileIds get() = mutable.value.mapNotNull { it.fileId }

    fun add(uris: List<Uri>, isPdf: (Uri) -> Boolean = { false }) {
        val room = MAX_ATTACHMENTS - mutable.value.size
        if (uris.size > room) onError("Attach at most 5 files.")
        uris.take(room.coerceAtLeast(0)).forEach { uri ->
            mutable.update { it + AttachmentDraft(uri, isPdf = isPdf(uri)) }
            scope.launch {
                files.upload(uri, FilePurposes.HELPDESK_ATTACHMENT)
                    .onSuccess { file -> mutable.update { list -> list.map { if (it.uri == uri) it.copy(fileId = file.id) else it } } }
                    .onFailure { failure ->
                        mutable.update { list -> list.filter { it.uri != uri } }
                        onError(failure.userMessage)
                    }
            }
        }
    }

    fun remove(uri: Uri) = mutable.update { list -> list.filter { it.uri != uri } }

    fun clear() = mutable.update { emptyList() }
}

// ---------------------------------------------------------------- list

@HiltViewModel
class HelpdeskListViewModel @Inject constructor(repository: HelpdeskRepository) :
    PagedListViewModel<Ticket>({ page -> repository.tickets(activeOnly = false, page = page) }) {
    init {
        reload()
    }
}

// ---------------------------------------------------------------- new ticket

enum class TicketField { Title, Description }

data class NewTicketUiState(
    val units: List<GateUnit> = emptyList(),
    val unitId: String? = null,
    val commonArea: Boolean = false,
    val category: String = "PLUMBING",
    val title: String = "",
    val description: String = "",
    val urgent: Boolean = false,
    val errors: Map<TicketField, String> = emptyMap(),
    val isLoading: Boolean = true,
    val isSubmitting: Boolean = false,
    val error: String? = null,
    /** Set after the ticket is raised. */
    val created: TicketDetail? = null,
)

@HiltViewModel
class NewTicketViewModel @Inject constructor(
    private val gate: GateRepository,
    private val helpdesk: HelpdeskRepository,
    files: FilesRepository = NoFiles,
) : ViewModel() {
    private val mutableState = MutableStateFlow(NewTicketUiState())
    val state: StateFlow<NewTicketUiState> = mutableState.asStateFlow()
    val attachments = AttachmentUploads(viewModelScope, files) { message -> mutableState.update { it.copy(error = message) } }

    init {
        viewModelScope.launch {
            gate.myUnits()
                .onSuccess { units -> mutableState.update { it.copy(units = units, unitId = units.firstOrNull()?.unitId, isLoading = false) } }
                .onFailure { failure -> mutableState.update { it.copy(isLoading = false, error = failure.userMessage) } }
        }
    }

    fun onUnit(id: String) = mutableState.update { it.copy(unitId = id) }
    fun onCommonArea(value: Boolean) = mutableState.update { it.copy(commonArea = value) }
    fun onCategory(value: String) = mutableState.update { it.copy(category = value, commonArea = it.commonArea || value == "COMMON_AREA" || value == "LIFT") }
    fun onTitle(value: String) = mutableState.update { it.copy(title = value.take(150), errors = it.errors - TicketField.Title, error = null) }
    fun onDescription(value: String) = mutableState.update { it.copy(description = value.take(2000), errors = it.errors - TicketField.Description, error = null) }
    fun onUrgent(value: Boolean) = mutableState.update { it.copy(urgent = value) }

    fun submit() {
        val s = mutableState.value
        if (s.isSubmitting || attachments.uploading) return
        val unitId = s.unitId ?: return
        val errors = buildMap {
            if (s.title.trim().length < 3) put(TicketField.Title, "Describe the problem in a few words.")
            if (s.description.trim().length < 3) put(TicketField.Description, "Add some details so staff know what to fix.")
        }
        if (errors.isNotEmpty()) {
            mutableState.update { it.copy(errors = errors) }
            return
        }
        mutableState.update { it.copy(isSubmitting = true, error = null) }
        viewModelScope.launch {
            helpdesk.create(
                MyTicketRequest(unitId, s.commonArea, s.category, s.title.trim(), s.description.trim(), s.urgent, attachments.fileIds),
            )
                .onSuccess { detail -> mutableState.update { it.copy(isSubmitting = false, created = detail) } }
                .onFailure { failure -> mutableState.update { it.copy(isSubmitting = false, error = failure.userMessage) } }
        }
    }
}

// ---------------------------------------------------------------- ticket

data class TicketUiState(
    val detail: TicketDetail? = null,
    val isLoading: Boolean = true,
    val loadError: String? = null,
    val reply: String = "",
    val busy: Boolean = false,
    val notice: String? = null,
)

@HiltViewModel
class TicketViewModel @Inject constructor(
    savedState: SavedStateHandle,
    private val helpdesk: HelpdeskRepository,
    files: FilesRepository = NoFiles,
) : ViewModel() {
    private val ticketId: String = checkNotNull(savedState["id"])
    private val mutableState = MutableStateFlow(TicketUiState())
    val state: StateFlow<TicketUiState> = mutableState.asStateFlow()
    val attachments = AttachmentUploads(viewModelScope, files) { message -> mutableState.update { it.copy(notice = message) } }

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            helpdesk.ticket(ticketId)
                .onSuccess { d -> mutableState.update { it.copy(detail = d, isLoading = false, loadError = null) } }
                .onFailure { failure -> mutableState.update { it.copy(isLoading = false, loadError = failure.userMessage) } }
        }
    }

    fun onReply(value: String) = mutableState.update { it.copy(reply = value.take(2000)) }

    fun sendReply() {
        val text = mutableState.value.reply.trim()
        if (text.isEmpty() || attachments.uploading) return
        if (mutableState.value.busy) return
        // Cleared straight away; put back if sending fails.
        pendingReply = text
        mutableState.update { it.copy(reply = "") }
        val files = attachments.fileIds
        act("Reply sent.") { helpdesk.comment(ticketId, text, files) }
    }

    private var pendingReply: String? = null

    fun cancel() = act("Ticket cancelled.") { helpdesk.cancel(ticketId) }
    fun confirm() = act("Thank you. The ticket is closed.") { helpdesk.confirm(ticketId) }
    fun reopen(reason: String) = act("Ticket reopened.") { helpdesk.reopen(ticketId, reason.trim()) }
    fun rate(rating: Int, comment: String?) = act("Thank you for the feedback.") { helpdesk.rate(ticketId, rating, comment?.trim()?.ifEmpty { null }) }

    private fun act(success: String, block: suspend () -> Result<TicketDetail>) {
        if (mutableState.value.busy) return
        mutableState.update { it.copy(busy = true) }
        viewModelScope.launch {
            block()
                .onSuccess { d ->
                    pendingReply = null
                    attachments.clear()
                    mutableState.update { it.copy(detail = d, busy = false, notice = success) }
                }
                .onFailure { failure ->
                    val restore = pendingReply
                    pendingReply = null
                    mutableState.update { it.copy(busy = false, notice = failure.userMessage, reply = restore ?: it.reply) }
                }
        }
    }

    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }
}
