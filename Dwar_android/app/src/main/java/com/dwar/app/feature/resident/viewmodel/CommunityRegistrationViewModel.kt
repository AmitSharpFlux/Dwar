package com.dwar.app.feature.resident.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.MobileCommunity
import com.dwar.app.core.network.ResidentRegistrationRequest
import com.dwar.app.core.network.userMessage
import com.dwar.app.core.paging.PagedSearch
import com.dwar.app.core.paging.PagedSearchState
import com.dwar.app.feature.resident.data.ResidentRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

enum class RegistrationField { Community, FirstName, LastName, Email, Phone, ResidentType }

data class CommunityRegistrationUiState(
    val community: MobileCommunity? = null,
    val firstName: String = "",
    val lastName: String = "",
    val email: String = "",
    val phone: String = "",
    val residentTypeId: String? = null,
    val fieldErrors: Map<RegistrationField, String> = emptyMap(),
    val isSubmitting: Boolean = false,
    val submitError: String? = null,
    val submitted: Boolean = false,
)

/** Self-registration into one Community. Validation mirrors the backend ResidentCreateRequest rules. */
@HiltViewModel
class CommunityRegistrationViewModel @Inject constructor(
    private val repository: ResidentRepository,
) : ViewModel() {
    private val mutableState = MutableStateFlow(CommunityRegistrationUiState())
    val state: StateFlow<CommunityRegistrationUiState> = mutableState.asStateFlow()

    private val communitySearch = PagedSearch(viewModelScope) { text, page -> repository.availableCommunities(text, page) }
    val communities: StateFlow<PagedSearchState<MobileCommunity>> = communitySearch.state

    init {
        communitySearch.start()
    }

    fun onCommunitySearchChange(text: String) = communitySearch.onQueryChange(text)
    fun loadMoreCommunities() = communitySearch.loadMore()
    fun retryCommunities() = communitySearch.retry()

    fun onCommunitySelected(community: MobileCommunity) = edit(RegistrationField.Community) { it.copy(community = community) }
    fun onFirstNameChange(value: String) = edit(RegistrationField.FirstName) { it.copy(firstName = value.take(NAME_MAX)) }
    fun onLastNameChange(value: String) = edit(RegistrationField.LastName) { it.copy(lastName = value.take(NAME_MAX)) }
    fun onEmailChange(value: String) = edit(RegistrationField.Email) { it.copy(email = value.take(EMAIL_MAX)) }
    fun onPhoneChange(value: String) = edit(RegistrationField.Phone) { it.copy(phone = value.filter { c -> c.isDigit() || c == '+' }.take(PHONE_MAX)) }
    fun onResidentTypeSelected(value: String?) = edit(RegistrationField.ResidentType) { it.copy(residentTypeId = value) }

    fun submit() {
        val current = mutableState.value
        if (current.isSubmitting) return
        val errors = validate(current)
        if (errors.isNotEmpty()) {
            mutableState.update { it.copy(fieldErrors = errors) }
            return
        }
        val community = requireNotNull(current.community)
        val request = ResidentRegistrationRequest(
            organizationId = community.organizationId,
            communityId = community.communityId,
            firstName = current.firstName.trim(),
            lastName = current.lastName.trim(),
            email = current.email.trim().ifEmpty { null },
            phone = current.phone.trim().ifEmpty { null },
            residentTypeId = requireNotNull(current.residentTypeId),
        )
        mutableState.update { it.copy(isSubmitting = true, submitError = null) }
        viewModelScope.launch {
            repository.register(request)
                .onSuccess { mutableState.update { it.copy(isSubmitting = false, submitted = true) } }
                .onFailure { failure -> mutableState.update { it.copy(isSubmitting = false, submitError = failure.userMessage) } }
        }
    }

    private fun edit(field: RegistrationField, change: (CommunityRegistrationUiState) -> CommunityRegistrationUiState) =
        mutableState.update { change(it).copy(fieldErrors = it.fieldErrors - field, submitError = null) }

    private fun validate(state: CommunityRegistrationUiState): Map<RegistrationField, String> = buildMap {
        if (state.community == null) put(RegistrationField.Community, "Choose your community.")
        if (state.firstName.isBlank()) put(RegistrationField.FirstName, "Enter your first name.")
        if (state.lastName.isBlank()) put(RegistrationField.LastName, "Enter your last name.")
        val email = state.email.trim()
        if (email.isNotEmpty() && !EMAIL_PATTERN.matches(email)) put(RegistrationField.Email, "Enter a valid email address.")
        val phone = state.phone.trim()
        if (phone.isNotEmpty() && !PHONE_PATTERN.matches(phone)) {
            put(RegistrationField.Phone, "Use international format, for example +919876543210.")
        }
        if (state.residentTypeId == null) put(RegistrationField.ResidentType, "Choose a resident type.")
    }

    private companion object {
        const val NAME_MAX = 100
        const val EMAIL_MAX = 320
        const val PHONE_MAX = 16
        val EMAIL_PATTERN = Regex("^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$")
        /** Same rule as the backend: ^\+[1-9]\d{7,14}$ */
        val PHONE_PATTERN = Regex("^\\+[1-9]\\d{7,14}$")
    }
}
