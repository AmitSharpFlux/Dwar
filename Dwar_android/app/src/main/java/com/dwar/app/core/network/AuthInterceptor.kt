package com.dwar.app.core.network

import com.dwar.app.core.session.SessionManager
import okhttp3.Interceptor
import okhttp3.Response
import javax.inject.Inject

/** Attaches the bearer token centrally and ends the session when the backend rejects it. */
class AuthInterceptor @Inject constructor(private val sessionManager: SessionManager) : Interceptor {
    override fun intercept(chain: Interceptor.Chain): Response {
        val token = sessionManager.validToken()
        val request = chain.request().newBuilder().apply {
            if (token != null) header("Authorization", "Bearer $token")
        }.build()
        val response = chain.proceed(request)
        // Only a 401 on an authenticated call means the session is gone; a failed login is just a 401 without a token.
        if (response.code == 401 && token != null) sessionManager.expire()
        return response
    }
}
