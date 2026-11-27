package com.dwar.app.core.session

import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.asSharedFlow
import java.time.Clock
import java.time.Instant
import java.time.OffsetDateTime
import javax.inject.Inject
import javax.inject.Singleton

data class Session(val token: String, val expiresAt: String) {
    /** Unparseable expiry is treated as expired so a corrupt session can never be used. */
    fun isExpired(now: Instant): Boolean =
        runCatching { !OffsetDateTime.parse(expiresAt).toInstant().isAfter(now) }.getOrDefault(true)
}

/** Persistence for the signed-in session. Production implementation: SecureTokenStore. */
interface SessionStore {
    fun read(): Session?
    fun save(session: Session)
    fun clear()
}

/**
 * Single owner of the session lifecycle. Emits [expired] when the token runs out or the
 * backend rejects it, so the app can return to the login screen from anywhere.
 */
@Singleton
class SessionManager @Inject constructor(
    private val store: SessionStore,
    private val clock: Clock,
) {
    private val expiredEvents = MutableSharedFlow<Unit>(extraBufferCapacity = 1)
    val expired: SharedFlow<Unit> = expiredEvents.asSharedFlow()

    /** The token to send, or null when signed out. An expired token is cleared and reported. */
    fun validToken(): String? {
        val session = store.read() ?: return null
        if (session.isExpired(clock.instant())) {
            expire()
            return null
        }
        return session.token
    }

    fun start(session: Session) = store.save(session)

    fun end() = store.clear()

    fun expire() {
        store.clear()
        expiredEvents.tryEmit(Unit)
    }
}
