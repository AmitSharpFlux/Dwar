package com.dwar.app.core.security

import android.content.Context
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey
import com.dwar.app.core.session.Session
import com.dwar.app.core.session.SessionStore
import dagger.hilt.android.qualifiers.ApplicationContext
import javax.inject.Inject
import javax.inject.Singleton

/**
 * Stores the JWT and its expiry in EncryptedSharedPreferences, keyed by an Android Keystore
 * AES-256-GCM master key. Passwords are never stored.
 */
@Singleton
class SecureTokenStore @Inject constructor(@ApplicationContext context: Context) : SessionStore {
    private val preferences = EncryptedSharedPreferences.create(
        context,
        FILE_NAME,
        MasterKey.Builder(context).setKeyScheme(MasterKey.KeyScheme.AES256_GCM).build(),
        EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
        EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM,
    )

    override fun read(): Session? {
        val token = preferences.getString(KEY_TOKEN, null) ?: return null
        val expiresAt = preferences.getString(KEY_EXPIRES_AT, null) ?: return null
        return Session(token, expiresAt)
    }

    override fun save(session: Session) {
        preferences.edit().putString(KEY_TOKEN, session.token).putString(KEY_EXPIRES_AT, session.expiresAt).apply()
    }

    override fun clear() {
        preferences.edit().clear().apply()
    }

    private companion object {
        const val FILE_NAME = "dwar_session"
        const val KEY_TOKEN = "token"
        const val KEY_EXPIRES_AT = "expires_at"
    }
}
