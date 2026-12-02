package com.dwar.app.feature.gate.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.AlertRequest
import com.dwar.app.core.network.AppNotification
import com.dwar.app.core.network.Attendance
import com.dwar.app.core.network.DailyHelp
import com.dwar.app.core.network.GatePass
import com.dwar.app.core.network.GateUnit
import com.dwar.app.core.network.GateVisit
import com.dwar.app.core.network.MyDailyHelpRequest
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.PassRequest
import com.dwar.app.core.network.Vehicle
import com.dwar.app.core.network.VehicleRequest
import com.dwar.app.core.network.userMessage
import com.dwar.app.feature.gate.data.GateRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import java.time.Clock
import java.time.LocalTime
import java.time.OffsetDateTime
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import javax.inject.Inject
import android.net.Uri
import com.dwar.app.core.network.FilePurposes
import com.dwar.app.feature.files.FilesRepository
import com.dwar.app.feature.files.NoFiles

private val PHONE = Regex("^\\+?[0-9]{7,15}$")

// ---------------------------------------------------------------- home: visitors waiting + notifications

data class ResidentGateUiState(
    val waiting: List<GateVisit> = emptyList(),
    val unread: Int = 0,
    val busy: Set<String> = emptySet(),
    val isRaisingAlert: Boolean = false,
    val notice: String? = null,
)

/** The gate part of the resident home: requests waiting for an answer, parcels at the gate, unread count and SOS. */
@HiltViewModel
class ResidentGateViewModel @Inject constructor(private val repository: GateRepository) : ViewModel() {
    private val mutableState = MutableStateFlow(ResidentGateUiState())
    val state: StateFlow<ResidentGateUiState> = mutableState.asStateFlow()

    init {
        // A push (visitor at the gate, parcel…) refreshes the home screen at once.
        viewModelScope.launch { com.dwar.app.core.push.PushEvents.received.collect { refresh() } }
    }

    /** Called on open and every 10 seconds while the home screen is visible. Quiet: keeps the last data on failure. */
    fun refresh() {
        viewModelScope.launch {
            val waiting = repository.myVisits(pendingOnly = true, page = 1)
            val unread = repository.unreadCount()
            mutableState.update { it.copy(waiting = waiting.map { p -> p.items }.getOrDefault(it.waiting), unread = unread.getOrDefault(it.unread)) }
        }
    }

    fun approve(visitId: String) = decide(visitId) { repository.approve(visitId) }

    fun deny(visitId: String, reason: String?) = decide(visitId) { repository.deny(visitId, reason) }

    private fun decide(visitId: String, block: suspend () -> Result<GateVisit>) {
        if (visitId in mutableState.value.busy) return
        mutableState.update { it.copy(busy = it.busy + visitId) }
        viewModelScope.launch {
            val result = block()
            mutableState.update {
                it.copy(
                    busy = it.busy - visitId,
                    notice = result.fold(
                        { visit -> if (visit.status == "APPROVED") "Visitor approved. The guard will let them in." else "Visitor denied. The guard has been told." },
                        { failure -> failure.userMessage },
                    ),
                )
            }
            refresh()
        }
    }

    fun raiseAlert(type: String, message: String?) {
        if (mutableState.value.isRaisingAlert) return
        mutableState.update { it.copy(isRaisingAlert = true) }
        viewModelScope.launch {
            val result = repository.raiseAlert(AlertRequest(null, type, message?.trim()?.ifEmpty { null }))
            mutableState.update { it.copy(isRaisingAlert = false, notice = result.fold({ "Alert sent to security." }, { f -> f.userMessage })) }
        }
    }

    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }
}

// ---------------------------------------------------------------- pre-approvals

/** Validity choices offered when pre-approving a visitor (MyGate-style quick options instead of date pickers). */
enum class PassValidity { Next4Hours, Today, Tomorrow, Next7Days }

/** The pass window for a choice, in the phone's time zone. "Today" and "Tomorrow" run until the end of that day. */
fun passWindow(validity: PassValidity, clock: Clock, zone: ZoneId = ZoneId.systemDefault()): Pair<OffsetDateTime, OffsetDateTime> {
    val now = clock.instant().atZone(zone)
    val endOfDay = { days: Long -> now.toLocalDate().plusDays(days).atTime(LocalTime.MAX).atZone(zone).toOffsetDateTime() }
    return when (validity) {
        PassValidity.Next4Hours -> now.toOffsetDateTime() to now.plusHours(4).toOffsetDateTime()
        PassValidity.Today -> now.toOffsetDateTime() to endOfDay(0)
        PassValidity.Tomorrow -> now.toLocalDate().plusDays(1).atStartOfDay(zone).toOffsetDateTime() to endOfDay(1)
        PassValidity.Next7Days -> now.toOffsetDateTime() to endOfDay(7)
    }
}

enum class PassField { Unit, Name, Phone }

data class PassesUiState(
    val units: List<GateUnit> = emptyList(),
    val passes: List<GatePass> = emptyList(),
    val isLoading: Boolean = true,
    val loadError: String? = null,
    val unitId: String? = null,
    val visitorType: String = "GUEST",
    val name: String = "",
    val phone: String = "",
    val company: String = "",
    val validity: PassValidity = PassValidity.Today,
    val maxEntries: Int = 1,
    val errors: Map<PassField, String> = emptyMap(),
    val isSaving: Boolean = false,
    /** The pass just created, shown with its code to share. */
    val created: GatePass? = null,
    val notice: String? = null,
)

@HiltViewModel
class PassesViewModel @Inject constructor(private val repository: GateRepository, private val clock: Clock) : ViewModel() {
    private val mutableState = MutableStateFlow(PassesUiState())
    val state: StateFlow<PassesUiState> = mutableState.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            val units = repository.myUnits()
            val passes = repository.myPasses(1)
            mutableState.update {
                it.copy(
                    units = units.getOrDefault(it.units),
                    unitId = it.unitId ?: units.getOrNull()?.firstOrNull()?.unitId,
                    passes = passes.map(PagedResult<GatePass>::items).getOrDefault(it.passes),
                    isLoading = false,
                    loadError = (units.exceptionOrNull() ?: passes.exceptionOrNull())?.userMessage,
                )
            }
        }
    }

    fun onUnit(id: String) = edit(PassField.Unit) { it.copy(unitId = id) }
    fun onType(type: String) = mutableState.update { it.copy(visitorType = type) }
    fun onName(value: String) = edit(PassField.Name) { it.copy(name = value.take(100)) }
    fun onPhone(value: String) = edit(PassField.Phone) { it.copy(phone = value.filter { c -> c.isDigit() || c == '+' }.take(16)) }
    fun onCompany(value: String) = mutableState.update { it.copy(company = value.take(100)) }
    fun onValidity(value: PassValidity) = mutableState.update { it.copy(validity = value) }
    fun onMaxEntries(value: Int) = mutableState.update { it.copy(maxEntries = value.coerceIn(1, 100)) }

    fun create() {
        val s = mutableState.value
        if (s.isSaving) return
        val errors = buildMap {
            if (s.unitId == null) put(PassField.Unit, "Choose the flat.")
            if (s.name.isBlank()) put(PassField.Name, "Enter the visitor's name.")
            if (s.phone.isNotEmpty() && !PHONE.matches(s.phone)) put(PassField.Phone, "Enter a valid phone number.")
        }
        if (errors.isNotEmpty()) {
            mutableState.update { it.copy(errors = errors) }
            return
        }
        val (from, until) = passWindow(s.validity, clock)
        mutableState.update { it.copy(isSaving = true) }
        viewModelScope.launch {
            repository.createPass(
                PassRequest(
                    unitId = s.unitId!!,
                    visitorType = s.visitorType,
                    visitorName = s.name.trim(),
                    visitorPhone = s.phone.ifBlank { null },
                    company = s.company.trim().ifEmpty { null },
                    validFrom = from.format(DateTimeFormatter.ISO_OFFSET_DATE_TIME),
                    validUntil = until.format(DateTimeFormatter.ISO_OFFSET_DATE_TIME),
                    maxEntries = s.maxEntries,
                ),
            )
                .onSuccess { pass ->
                    mutableState.update { it.copy(isSaving = false, created = pass, name = "", phone = "", company = "", maxEntries = 1, passes = listOf(pass) + it.passes) }
                }
                .onFailure { failure -> mutableState.update { it.copy(isSaving = false, notice = failure.userMessage) } }
        }
    }

    fun cancel(passId: String) {
        viewModelScope.launch {
            repository.cancelPass(passId)
                .onSuccess { cancelled -> mutableState.update { it.copy(notice = "Pre-approval cancelled.", passes = it.passes.map { p -> if (p.id == passId) cancelled else p }) } }
                .onFailure { failure -> mutableState.update { it.copy(notice = failure.userMessage) } }
        }
    }

    fun onCreatedShown() = mutableState.update { it.copy(created = null) }
    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }

    private fun edit(field: PassField, change: (PassesUiState) -> PassesUiState) = mutableState.update { change(it).copy(errors = it.errors - field) }
}

// ---------------------------------------------------------------- daily help

data class DailyHelpUiState(
    val units: List<GateUnit> = emptyList(),
    val helpers: List<DailyHelp> = emptyList(),
    val isLoading: Boolean = true,
    val loadError: String? = null,
    val unitId: String? = null,
    val name: String = "",
    val phone: String = "",
    val category: String = "MAID",
    val nameError: String? = null,
    val phoneError: String? = null,
    val photoUri: Uri? = null,
    val photoFileId: String? = null,
    val photoUploading: Boolean = false,
    val isSaving: Boolean = false,
    val attendanceFor: DailyHelp? = null,
    val attendance: List<Attendance>? = null,
    val notice: String? = null,
)

@HiltViewModel
class DailyHelpViewModel @Inject constructor(
    private val repository: GateRepository,
    private val files: FilesRepository = NoFiles,
) : ViewModel() {
    private val mutableState = MutableStateFlow(DailyHelpUiState())
    val state: StateFlow<DailyHelpUiState> = mutableState.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            val units = repository.myUnits()
            val helpers = repository.myHelpers()
            mutableState.update {
                it.copy(
                    units = units.getOrDefault(it.units),
                    unitId = it.unitId ?: units.getOrNull()?.firstOrNull()?.unitId,
                    helpers = helpers.getOrDefault(it.helpers),
                    isLoading = false,
                    loadError = (units.exceptionOrNull() ?: helpers.exceptionOrNull())?.userMessage,
                )
            }
        }
    }

    fun onUnit(id: String) = mutableState.update { it.copy(unitId = id) }
    fun onName(value: String) = mutableState.update { it.copy(name = value.take(100), nameError = null) }
    fun onPhone(value: String) = mutableState.update { it.copy(phone = value.filter { c -> c.isDigit() || c == '+' }.take(16), phoneError = null) }
    fun onCategory(value: String) = mutableState.update { it.copy(category = value) }

    fun onPhoto(uri: Uri) {
        mutableState.update { it.copy(photoUri = uri, photoFileId = null, photoUploading = true) }
        viewModelScope.launch {
            files.upload(uri, FilePurposes.DAILY_HELP_PHOTO)
                .onSuccess { file -> mutableState.update { if (it.photoUri == uri) it.copy(photoFileId = file.id, photoUploading = false) else it } }
                .onFailure { failure ->
                    mutableState.update { if (it.photoUri == uri) it.copy(photoUri = null, photoUploading = false, notice = failure.userMessage) else it }
                }
        }
    }

    fun removePhoto() = mutableState.update { it.copy(photoUri = null, photoFileId = null, photoUploading = false) }

    fun add() {
        val s = mutableState.value
        if (s.isSaving || s.unitId == null || s.photoUploading) return
        val nameError = if (s.name.isBlank()) "Enter the name." else null
        val phoneError = if (s.phone.isNotEmpty() && !PHONE.matches(s.phone)) "Enter a valid phone number." else null
        if (nameError != null || phoneError != null) {
            mutableState.update { it.copy(nameError = nameError, phoneError = phoneError) }
            return
        }
        mutableState.update { it.copy(isSaving = true) }
        viewModelScope.launch {
            repository.addHelper(MyDailyHelpRequest(s.unitId, s.name.trim(), s.phone.ifBlank { null }, s.category, s.photoFileId))
                .onSuccess { help ->
                    mutableState.update {
                        it.copy(isSaving = false, name = "", phone = "", photoUri = null, photoFileId = null, notice = "Daily help added. Share the passcode with them.",helpers = (it.helpers.filter { h -> h.id != help.id } + help).sortedBy { h -> h.name })
                    }
                }
                .onFailure { failure -> mutableState.update { it.copy(isSaving = false, notice = failure.userMessage) } }
        }
    }

    fun remove(help: DailyHelp) {
        val unitId = help.units.firstOrNull()?.unitId ?: return
        viewModelScope.launch {
            repository.removeHelper(help.id, unitId)
                .onSuccess { mutableState.update { it.copy(notice = "Daily help removed from your flat.") }; load() }
                .onFailure { failure -> mutableState.update { it.copy(notice = failure.userMessage) } }
        }
    }

    fun showAttendance(help: DailyHelp) {
        mutableState.update { it.copy(attendanceFor = help, attendance = null) }
        viewModelScope.launch {
            repository.helperAttendance(help.id)
                .onSuccess { list -> mutableState.update { it.copy(attendance = list) } }
                .onFailure { failure -> mutableState.update { it.copy(attendanceFor = null, notice = failure.userMessage) } }
        }
    }

    fun hideAttendance() = mutableState.update { it.copy(attendanceFor = null, attendance = null) }
    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }
}

// ---------------------------------------------------------------- vehicles

data class VehiclesUiState(
    val units: List<GateUnit> = emptyList(),
    val vehicles: List<Vehicle> = emptyList(),
    val isLoading: Boolean = true,
    val loadError: String? = null,
    val unitId: String? = null,
    val number: String = "",
    val type: String = "CAR",
    val description: String = "",
    val numberError: String? = null,
    val isSaving: Boolean = false,
    val notice: String? = null,
)

@HiltViewModel
class VehiclesViewModel @Inject constructor(private val repository: GateRepository) : ViewModel() {
    private val mutableState = MutableStateFlow(VehiclesUiState())
    val state: StateFlow<VehiclesUiState> = mutableState.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            val units = repository.myUnits()
            val vehicles = repository.myVehicles()
            mutableState.update {
                it.copy(
                    units = units.getOrDefault(it.units),
                    unitId = it.unitId ?: units.getOrNull()?.firstOrNull()?.unitId,
                    vehicles = vehicles.getOrDefault(it.vehicles),
                    isLoading = false,
                    loadError = (units.exceptionOrNull() ?: vehicles.exceptionOrNull())?.userMessage,
                )
            }
        }
    }

    fun onUnit(id: String) = mutableState.update { it.copy(unitId = id) }
    fun onNumber(value: String) = mutableState.update { it.copy(number = value.uppercase().take(20), numberError = null) }
    fun onType(value: String) = mutableState.update { it.copy(type = value) }
    fun onDescription(value: String) = mutableState.update { it.copy(description = value.take(100)) }

    fun add() {
        val s = mutableState.value
        if (s.isSaving || s.unitId == null) return
        if (s.number.count(Char::isLetterOrDigit) < 2) {
            mutableState.update { it.copy(numberError = "Enter the registration number.") }
            return
        }
        mutableState.update { it.copy(isSaving = true) }
        viewModelScope.launch {
            repository.addVehicle(VehicleRequest(s.unitId, s.number, s.type, s.description.trim().ifEmpty { null }))
                .onSuccess { v -> mutableState.update { it.copy(isSaving = false, number = "", description = "", notice = "Vehicle added.", vehicles = it.vehicles + v) } }
                .onFailure { failure -> mutableState.update { it.copy(isSaving = false, notice = failure.userMessage) } }
        }
    }

    fun remove(vehicle: Vehicle) {
        viewModelScope.launch {
            repository.removeVehicle(vehicle.id)
                .onSuccess { mutableState.update { it.copy(notice = "Vehicle removed.", vehicles = it.vehicles.filter { v -> v.id != vehicle.id }) } }
                .onFailure { failure -> mutableState.update { it.copy(notice = failure.userMessage) } }
        }
    }

    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }
}

// ---------------------------------------------------------------- paged lists: visitor history and notifications

data class PagedListState<T>(
    val items: List<T> = emptyList(),
    val totalCount: Int = 0,
    val page: Int = 0,
    val isLoading: Boolean = false,
    val error: String? = null,
) {
    val hasMore: Boolean get() = items.size < totalCount
}

/** Simple "load more" list over any paged endpoint. */
abstract class PagedListViewModel<T>(private val fetch: suspend (Int) -> Result<PagedResult<T>>) : ViewModel() {
    protected val mutableState = MutableStateFlow(PagedListState<T>())
    val state: StateFlow<PagedListState<T>> = mutableState.asStateFlow()

    fun reload() = load(1)

    fun loadMore() {
        val s = mutableState.value
        if (!s.isLoading && s.hasMore && s.error == null) load(s.page + 1)
    }

    private fun load(page: Int) {
        mutableState.update { it.copy(isLoading = true, error = null) }
        viewModelScope.launch {
            fetch(page)
                .onSuccess { p -> mutableState.update { it.copy(items = if (page == 1) p.items else it.items + p.items, totalCount = p.totalCount, page = page, isLoading = false) } }
                .onFailure { failure -> mutableState.update { it.copy(isLoading = false, error = failure.userMessage) } }
        }
    }
}

@HiltViewModel
class VisitorHistoryViewModel @Inject constructor(repository: GateRepository) :
    PagedListViewModel<GateVisit>({ page -> repository.myVisits(pendingOnly = false, page = page) }) {
    init {
        reload()
    }
}

@HiltViewModel
class NotificationsViewModel @Inject constructor(private val repository: GateRepository) :
    PagedListViewModel<AppNotification>({ page -> repository.notifications(page) }) {
    init {
        reload()
    }

    fun markAllRead() {
        viewModelScope.launch { repository.markAllRead().onSuccess { reload() } }
    }

    fun open(notification: AppNotification) {
        if (notification.readAt != null) return
        viewModelScope.launch {
            repository.markRead(notification.id).onSuccess {
                mutableState.update { s -> s.copy(items = s.items.map { if (it.id == notification.id) it.copy(readAt = "read") else it }) }
            }
        }
    }
}
