package com.dwar.app.feature.auth.data

import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.CurrentUser
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.ForgotPasswordRequest
import com.dwar.app.core.network.LoginRequest
import com.dwar.app.core.network.resultOf
import com.dwar.app.core.session.Session
import com.dwar.app.core.session.SessionManager
import javax.inject.Inject

interface AuthRepository {
    suspend fun login(email: String, password: String): Result<CurrentUser>
    /** Restores a saved, unexpired session by loading the current user. */
    suspend fun restore(): Result<CurrentUser>
    fun logout()

    /** Asks for a password-reset email in the app language. Succeeds whether or not the address has an account. */
    suspend fun forgotPassword(email: String, language: String): Result<Unit> =
        Result.failure(ApiFailure.Rejected("Password reset is not available."))
}

class AuthRepositoryImpl @Inject constructor(
    private val api: DwarApi,
    private val executor: ApiCallExecutor,
    private val sessionManager: SessionManager,
) : AuthRepository {

    override suspend fun login(email: String, password: String): Result<CurrentUser> = resultOf {
        val login = try {
            executor.execute { api.login(LoginRequest(email.trim(), password)) }
        } catch (unauthorized: ApiFailure.Unauthorized) {
            throw ApiFailure.Rejected("Email or password is incorrect.")
        }
        sessionManager.start(Session(login.token, login.expiresAt))
        try {
            executor.execute { api.currentUser() }
        } catch (failure: Exception) {
            sessionManager.end()
            throw failure
        }
    }

    override suspend fun restore(): Result<CurrentUser> = resultOf {
        sessionManager.validToken() ?: throw ApiFailure.Unauthorized()
        executor.execute { api.currentUser() }
    }

    override fun logout() = sessionManager.end()

    override suspend fun forgotPassword(email: String, language: String): Result<Unit> = resultOf {
        executor.execute { api.forgotPassword(ForgotPasswordRequest(email.trim(), language)) }
        Unit
    }
}
