package com.dwar.app.feature.auth.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.i18n.AppText
import com.dwar.app.core.network.CurrentUser
import com.dwar.app.core.network.userMessage
import com.dwar.app.feature.auth.data.AuthRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class LoginUiState(
    val email: String = "",
    val password: String = "",
    val emailError: String? = null,
    val passwordError: String? = null,
    val isSubmitting: Boolean = false,
    val errorMessage: String? = null,
    val signedInUser: CurrentUser? = null,
    /** Forgot-password dialog: sending, sent (English message to show), or an error. */
    val resetSending: Boolean = false,
    val resetSent: Boolean = false,
    val resetError: String? = null,
)

@HiltViewModel
class LoginViewModel @Inject constructor(
    private val authRepository: AuthRepository,
) : ViewModel() {
    private val mutableState = MutableStateFlow(LoginUiState())
    val state: StateFlow<LoginUiState> = mutableState.asStateFlow()

    fun onEmailChange(value: String) = mutableState.update { it.copy(email = value, emailError = null, errorMessage = null) }

    fun onPasswordChange(value: String) = mutableState.update { it.copy(password = value, passwordError = null, errorMessage = null) }

    fun submit() {
        val current = mutableState.value
        if (current.isSubmitting) return
        val emailError = when {
            current.email.isBlank() -> "Enter your email."
            !EMAIL_PATTERN.matches(current.email.trim()) -> "Enter a valid email address."
            else -> null
        }
        val passwordError = if (current.password.isEmpty()) "Enter your password." else null
        if (emailError != null || passwordError != null) {
            mutableState.update { it.copy(emailError = emailError, passwordError = passwordError) }
            return
        }
        mutableState.update { it.copy(isSubmitting = true, errorMessage = null) }
        viewModelScope.launch {
            authRepository.login(current.email, current.password)
                .onSuccess { user -> mutableState.update { it.copy(isSubmitting = false, password = "", signedInUser = user) } }
                .onFailure { failure -> mutableState.update { it.copy(isSubmitting = false, errorMessage = failure.userMessage) } }
        }
    }

    fun forgotPassword(email: String) {
        val address = email.trim()
        if (!EMAIL_PATTERN.matches(address)) {
            mutableState.update { it.copy(resetError = "Enter a valid email address.") }
            return
        }
        if (mutableState.value.resetSending) return
        mutableState.update { it.copy(resetSending = true, resetError = null) }
        viewModelScope.launch {
            authRepository.forgotPassword(address, AppText.language.code)
                .onSuccess { mutableState.update { it.copy(resetSending = false, resetSent = true) } }
                .onFailure { failure -> mutableState.update { it.copy(resetSending = false, resetError = failure.userMessage) } }
        }
    }

    fun onResetDialogClosed() = mutableState.update { it.copy(resetSending = false, resetSent = false, resetError = null) }

    fun onSignedInHandled() = mutableState.update { it.copy(signedInUser = null) }

    private companion object {
        val EMAIL_PATTERN = Regex("^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$")
    }
}
