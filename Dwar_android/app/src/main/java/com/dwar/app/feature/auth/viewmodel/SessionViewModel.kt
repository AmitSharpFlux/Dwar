package com.dwar.app.feature.auth.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.CurrentUser
import com.dwar.app.core.push.PushRegistration
import com.dwar.app.core.session.SessionManager
import com.dwar.app.feature.auth.data.AuthRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import javax.inject.Inject

sealed interface SessionState {
    data object Restoring : SessionState
    /** A saved session exists but the server could not be reached to confirm it. */
    data class RestoreFailed(val message: String) : SessionState
    data class SignedOut(val notice: String? = null) : SessionState
    data class SignedIn(val user: CurrentUser) : SessionState
}

/** App-level session: restores on launch, reacts to expiry anywhere in the app, and logs out. */
@HiltViewModel
class SessionViewModel @Inject constructor(
    private val authRepository: AuthRepository,
    sessionManager: SessionManager,
    private val push: PushRegistration,
) : ViewModel() {
    private val mutableState = MutableStateFlow<SessionState>(SessionState.Restoring)
    val state: StateFlow<SessionState> = mutableState.asStateFlow()

    init {
        restore()
        viewModelScope.launch {
            sessionManager.expired.collect {
                if (mutableState.value is SessionState.SignedIn) {
                    mutableState.value = SessionState.SignedOut(SESSION_EXPIRED_NOTICE)
                }
            }
        }
    }

    fun restore() {
        mutableState.value = SessionState.Restoring
        viewModelScope.launch {
            mutableState.value = authRepository.restore().fold(
                onSuccess = { push.sync(); SessionState.SignedIn(it) },
                onFailure = { failure ->
                    when (failure) {
                        is ApiFailure.Network, is ApiFailure.Server -> SessionState.RestoreFailed(failure.message.orEmpty())
                        else -> SessionState.SignedOut()
                    }
                },
            )
        }
    }

    fun onSignedIn(user: CurrentUser) {
        mutableState.value = SessionState.SignedIn(user)
        push.sync()
    }

    /** Stops push to this phone first (it needs the session), then signs out. */
    fun logout() {
        viewModelScope.launch {
            push.unregister()
            authRepository.logout()
            mutableState.value = SessionState.SignedOut()
        }
    }

    companion object {
        const val SESSION_EXPIRED_NOTICE = "Your session has expired. Please sign in again."
    }
}
