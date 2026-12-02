package com.dwar.app.feature.gate.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.CodeMatch
import com.dwar.app.core.network.DailyHelp
import com.dwar.app.core.network.GateAlert
import com.dwar.app.core.network.GateCommunity
import com.dwar.app.core.network.GateUnit
import com.dwar.app.core.network.GateVisit
import com.dwar.app.core.network.Vehicle
import com.dwar.app.core.network.WalkInRequest
import com.dwar.app.core.network.userMessage
import com.dwar.app.core.paging.PagedSearch
import com.dwar.app.core.paging.PagedSearchState
import com.dwar.app.feature.gate.data.GateRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject
import android.net.Uri
import com.dwar.app.core.network.FilePurposes
import com.dwar.app.feature.files.FilesRepository
import com.dwar.app.feature.files.NoFiles

data class GuardUiState(
    val communities: List<GateCommunity> = emptyList(),
    val community: GateCommunity? = null,
    val isLoading: Boolean = true,
    val loadError: String? = null,
    val active: List<GateVisit> = emptyList(),
    val helpersInside: List<DailyHelp> = emptyList(),
    val alerts: List<GateAlert> = emptyList(),
    val code: String = "",
    val codeMatch: CodeMatch? = null,
    val isVerifying: Boolean = false,
    val busy: Set<String> = emptySet(),
    val vehicleQuery: String = "",
    val vehicleResults: List<Vehicle>? = null,
    /** English text; the screen translates it when shown. */
    val notice: String? = null,
)

/** The gate desk: one community at a time, refreshed while the screen is visible so residents' answers appear by themselves. */
@HiltViewModel
class GuardViewModel @Inject constructor(private val repository: GateRepository) : ViewModel() {
    private val mutableState = MutableStateFlow(GuardUiState())
    val state: StateFlow<GuardUiState> = mutableState.asStateFlow()

    init {
        loadCommunities()
        // A push (e.g. a resident's alert or answer) refreshes the desk at once.
        viewModelScope.launch { com.dwar.app.core.push.PushEvents.received.collect { refresh() } }
    }

    fun loadCommunities() {
        mutableState.update { it.copy(isLoading = true, loadError = null) }
        viewModelScope.launch {
            repository.guardCommunities()
                .onSuccess { list ->
                    val keep = mutableState.value.community?.takeIf { c -> list.any { it.communityId == c.communityId } }
                    mutableState.update { it.copy(communities = list, community = keep ?: list.firstOrNull(), isLoading = false) }
                    if (list.isEmpty()) mutableState.update { it.copy(loadError = NO_COMMUNITY) } else refresh()
                }
                .onFailure { failure -> mutableState.update { it.copy(isLoading = false, loadError = failure.userMessage) } }
        }
    }

    fun selectCommunity(community: GateCommunity) {
        mutableState.update { GuardUiState(communities = it.communities, community = community, isLoading = false) }
        refresh()
    }

    /** Reloads the lists. Used on open, after every action and by the 10-second poll; failures are shown only when [reportErrors]. */
    fun refresh(reportErrors: Boolean = false) {
        val community = mutableState.value.community ?: return
        viewModelScope.launch {
            val active = repository.active(community)
            val inside = repository.helpersInside(community)
            val alerts = repository.openAlerts(community)
            if (mutableState.value.community?.communityId != community.communityId) return@launch
            mutableState.update {
                it.copy(
                    active = active.getOrDefault(it.active),
                    helpersInside = inside.getOrDefault(it.helpersInside),
                    alerts = alerts.getOrDefault(it.alerts),
                    notice = if (reportErrors) active.exceptionOrNull()?.userMessage ?: it.notice else it.notice,
                )
            }
        }
    }

    fun onCodeChange(value: String) = mutableState.update { it.copy(code = value.filter(Char::isDigit).take(6), codeMatch = null) }

    fun verifyCode() {
        val current = mutableState.value
        val community = current.community ?: return
        if (current.code.length != 6 || current.isVerifying) {
            if (current.code.length != 6) mutableState.update { it.copy(notice = "Enter the 6-digit code.") }
            return
        }
        mutableState.update { it.copy(isVerifying = true, codeMatch = null) }
        viewModelScope.launch {
            repository.verifyCode(community, current.code)
                .onSuccess { match -> mutableState.update { it.copy(isVerifying = false, codeMatch = match) } }
                .onFailure { failure -> mutableState.update { it.copy(isVerifying = false, notice = failure.userMessage) } }
        }
    }

    fun letInWithPass(guestCount: Int) {
        val pass = mutableState.value.codeMatch?.pass ?: return
        act(pass.id, "Visitor checked in.", clearCode = true) { repository.passCheckIn(it, pass.id, guestCount.coerceIn(1, 50)) }
    }

    fun toggleHelper(helpId: String, clearCode: Boolean = false) =
        act(helpId, null, clearCode) { community -> repository.toggleHelp(community, helpId).map { toggle -> toggle.also { noticeFor(it.action) } } }

    private fun noticeFor(action: String) =
        mutableState.update { it.copy(notice = if (action == "entered") "Daily help checked in." else "Daily help checked out.") }

    fun handOverParcel() {
        val current = mutableState.value
        val parcel = current.codeMatch?.parcel ?: return
        act(parcel.id, "Parcel handed over.", clearCode = true) { repository.collect(it, parcel.id, current.code) }
    }

    fun checkIn(visitId: String, confirmedByPhone: Boolean) = act(visitId, "Visitor checked in.") { repository.checkIn(it, visitId, confirmedByPhone) }

    fun checkOut(visitId: String) = act(visitId, "Visitor checked out.") { repository.checkOut(it, visitId) }

    fun acknowledge(alertId: String) = act(alertId, "Alert acknowledged.") { repository.acknowledgeAlert(it, alertId) }

    fun resolve(alertId: String) = act(alertId, "Alert resolved.") { repository.resolveAlert(it, alertId) }

    fun onVehicleQueryChange(value: String) = mutableState.update { it.copy(vehicleQuery = value.uppercase().take(20), vehicleResults = null) }

    fun searchVehicle() {
        val current = mutableState.value
        val community = current.community ?: return
        if (current.vehicleQuery.trim().length < 2) return
        viewModelScope.launch {
            repository.findVehicle(community, current.vehicleQuery.trim())
                .onSuccess { list -> mutableState.update { it.copy(vehicleResults = list) } }
                .onFailure { failure -> mutableState.update { it.copy(notice = failure.userMessage) } }
        }
    }

    fun showNotice(message: String) = mutableState.update { it.copy(notice = message) }

    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }

    /** Runs one action for an item: marks it busy, shows the result or error, then refreshes the lists. */
    private fun <T> act(id: String, success: String?, clearCode: Boolean = false, block: suspend (GateCommunity) -> Result<T>) {
        val community = mutableState.value.community ?: return
        if (id in mutableState.value.busy) return
        mutableState.update { it.copy(busy = it.busy + id) }
        viewModelScope.launch {
            val result = block(community)
            mutableState.update {
                it.copy(
                    busy = it.busy - id,
                    notice = result.fold({ _ -> success ?: it.notice }, { failure -> failure.userMessage }),
                    code = if (clearCode && result.isSuccess) "" else it.code,
                    codeMatch = if (clearCode && result.isSuccess) null else it.codeMatch,
                )
            }
            refresh()
        }
    }

    companion object {
        const val NO_COMMUNITY = "You are not assigned to guard any community. Ask your administrator."
    }
}

enum class WalkInField { Unit, Name, Phone }

data class WalkInUiState(
    val unit: GateUnit? = null,
    val visitorType: String = "GUEST",
    val name: String = "",
    val phone: String = "",
    val company: String = "",
    val vehicle: String = "",
    val guests: Int = 1,
    val leaveAtGate: Boolean = false,
    /** Picked/taken photo (shown right away) and its upload id once uploaded. */
    val photoUri: Uri? = null,
    val photoFileId: String? = null,
    val photoUploading: Boolean = false,
    val errors: Map<WalkInField, String> = emptyMap(),
    val isSubmitting: Boolean = false,
    val submitError: String? = null,
    /** Set after a successful submit: the server's English result message. */
    val done: String? = null,
)

/** New walk-in visitor (or parcel) for one flat. */
@HiltViewModel
class WalkInViewModel @Inject constructor(
    private val repository: GateRepository,
    private val files: FilesRepository = NoFiles,
) : ViewModel() {
    private val mutableState = MutableStateFlow(WalkInUiState())
    val state: StateFlow<WalkInUiState> = mutableState.asStateFlow()
    private var community: GateCommunity? = null
    private val unitSearch = PagedSearch(viewModelScope) { text, page ->
        community?.let { repository.units(it, text, page) } ?: Result.failure(IllegalStateException("No community"))
    }
    val units: StateFlow<PagedSearchState<GateUnit>> = unitSearch.state

    fun bind(community: GateCommunity) {
        if (this.community?.communityId == community.communityId) return
        this.community = community
        unitSearch.start()
    }

    fun onUnitSearch(text: String) = unitSearch.onQueryChange(text)
    fun loadMoreUnits() = unitSearch.loadMore()
    fun retryUnits() = unitSearch.retry()

    fun onUnit(unit: GateUnit) = edit(WalkInField.Unit) { it.copy(unit = unit) }
    fun onType(type: String) = mutableState.update { it.copy(visitorType = type, leaveAtGate = it.leaveAtGate && type == "DELIVERY") }
    fun onName(value: String) = edit(WalkInField.Name) { it.copy(name = value.take(100)) }
    fun onPhone(value: String) = edit(WalkInField.Phone) { it.copy(phone = value.filter { c -> c.isDigit() || c == '+' }.take(16)) }
    fun onCompany(value: String) = mutableState.update { it.copy(company = value.take(100)) }
    fun onVehicle(value: String) = mutableState.update { it.copy(vehicle = value.uppercase().take(20)) }
    fun onGuests(value: Int) = mutableState.update { it.copy(guests = value.coerceIn(1, 50)) }
    fun onLeaveAtGate(value: Boolean) = mutableState.update { it.copy(leaveAtGate = value && it.visitorType == "DELIVERY") }

    /** Uploads the visitor photo straight away, so saving the visit is instant. */
    fun onPhoto(uri: Uri) {
        mutableState.update { it.copy(photoUri = uri, photoFileId = null, photoUploading = true, submitError = null) }
        viewModelScope.launch {
            files.upload(uri, FilePurposes.VISITOR_PHOTO)
                .onSuccess { file -> mutableState.update { if (it.photoUri == uri) it.copy(photoFileId = file.id, photoUploading = false) else it } }
                .onFailure { failure ->
                    mutableState.update { if (it.photoUri == uri) it.copy(photoUri = null, photoUploading = false, submitError = failure.userMessage) else it }
                }
        }
    }

    fun removePhoto() = mutableState.update { it.copy(photoUri = null, photoFileId = null, photoUploading = false) }

    fun submit() {
        val current = mutableState.value
        val community = community ?: return
        if (current.isSubmitting || current.photoUploading) return
        val errors = buildMap {
            if (current.unit == null) put(WalkInField.Unit, "Choose the flat.")
            if (current.name.isBlank()) put(WalkInField.Name, "Enter the visitor's name.")
            if (current.phone.isNotEmpty() && !PHONE.matches(current.phone)) put(WalkInField.Phone, "Enter a valid phone number.")
        }
        if (errors.isNotEmpty()) {
            mutableState.update { it.copy(errors = errors) }
            return
        }
        mutableState.update { it.copy(isSubmitting = true, submitError = null) }
        viewModelScope.launch {
            repository.walkIn(
                WalkInRequest(
                    organizationId = community.organizationId,
                    communityId = community.communityId,
                    unitId = current.unit!!.unitId,
                    visitorType = current.visitorType,
                    visitorName = current.name.trim(),
                    visitorPhone = current.phone.ifBlank { null },
                    company = current.company.trim().ifEmpty { null },
                    vehicleNumber = current.vehicle.trim().ifEmpty { null },
                    guestCount = current.guests,
                    leaveAtGate = current.leaveAtGate,
                    photoFileId = current.photoFileId,
                ),
            )
                .onSuccess { visit ->
                    val message = when {
                        visit.residentsNotified == 0 -> "Visitor recorded. Nobody in this flat uses the app: call the resident."
                        visit.status == "AT_GATE" -> "Parcel recorded. The resident has the collection code."
                        else -> "Visitor recorded. Waiting for the resident to approve."
                    }
                    mutableState.update { it.copy(isSubmitting = false, done = message) }
                }
                .onFailure { failure -> mutableState.update { it.copy(isSubmitting = false, submitError = failure.userMessage) } }
        }
    }

    private fun edit(field: WalkInField, change: (WalkInUiState) -> WalkInUiState) =
        mutableState.update { change(it).copy(errors = it.errors - field, submitError = null) }

    private companion object {
        val PHONE = Regex("^\\+?[0-9]{7,15}$")
    }
}
