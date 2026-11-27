package com.dwar.app.feature.resident.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.ResidentOverview
import com.dwar.app.core.network.userMessage
import com.dwar.app.feature.resident.data.ResidentRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

sealed interface DashboardContent {
    data object Loading : DashboardContent
    /** The user has no resident profile or no active Community registration yet. */
    data object NotRegistered : DashboardContent
    data class Loaded(val overview: ResidentOverview) : DashboardContent
    data class Failed(val message: String) : DashboardContent
}

data class ResidentDashboardUiState(
    val content: DashboardContent = DashboardContent.Loading,
    val isRefreshing: Boolean = false,
    val resubmittingScopeIds: Set<String> = emptySet(),
    val notice: String? = null,
)

@HiltViewModel
class ResidentDashboardViewModel @Inject constructor(
    private val repository: ResidentRepository,
) : ViewModel() {
    private val mutableState = MutableStateFlow(ResidentDashboardUiState())
    val state: StateFlow<ResidentDashboardUiState> = mutableState.asStateFlow()

    init {
        load()
    }

    fun refresh() = load(isRefresh = true)

    fun showNotice(message: String) = mutableState.update { it.copy(notice = message) }

    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }

    fun resubmit(scopeId: String) {
        if (scopeId in mutableState.value.resubmittingScopeIds) return
        mutableState.update { it.copy(resubmittingScopeIds = it.resubmittingScopeIds + scopeId) }
        viewModelScope.launch {
            val result = repository.resubmit(scopeId)
            mutableState.update {
                it.copy(
                    resubmittingScopeIds = it.resubmittingScopeIds - scopeId,
                    notice = result.fold({ "Registration resubmitted for review." }, { failure -> failure.userMessage }),
                )
            }
            if (result.isSuccess) load(isRefresh = true)
        }
    }

    private fun load(isRefresh: Boolean = false) {
        mutableState.update {
            if (isRefresh && it.content is DashboardContent.Loaded) it.copy(isRefreshing = true)
            else it.copy(content = DashboardContent.Loading)
        }
        viewModelScope.launch {
            val result = repository.overview()
            mutableState.update { current ->
                result.fold(
                    onSuccess = { current.copy(content = DashboardContent.Loaded(it), isRefreshing = false) },
                    onFailure = { failure ->
                        when {
                            failure is ApiFailure.NotFound -> current.copy(content = DashboardContent.NotRegistered, isRefreshing = false)
                            // Keep showing the last good data on a failed pull-to-refresh.
                            current.content is DashboardContent.Loaded -> current.copy(isRefreshing = false, notice = failure.userMessage)
                            else -> current.copy(content = DashboardContent.Failed(failure.userMessage), isRefreshing = false)
                        }
                    },
                )
            }
        }
    }
}
