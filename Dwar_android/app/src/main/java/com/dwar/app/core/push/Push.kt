package com.dwar.app.core.push

import android.Manifest
import android.annotation.SuppressLint
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import androidx.core.app.NotificationCompat
import androidx.core.app.NotificationManagerCompat
import androidx.core.content.ContextCompat
import com.dwar.app.MainActivity
import com.dwar.app.R
import com.dwar.app.core.i18n.AppText
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.DeviceRequest
import com.dwar.app.core.network.DeviceTokenRequest
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.resultOf
import com.dwar.app.core.session.SessionStore
import com.google.firebase.FirebaseApp
import com.google.firebase.messaging.FirebaseMessaging
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.launch
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.withTimeoutOrNull
import javax.inject.Inject
import javax.inject.Singleton
import kotlin.coroutines.resume

/** Android notification channels. The server picks the channel: gate requests and alerts are urgent. */
object PushChannels {
    const val URGENT = "gate_urgent"
    const val GENERAL = "general"

    /** Creates (or renames, after a language change) the channels. Safe to call repeatedly. */
    fun create(context: Context) {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.O) return
        val manager = context.getSystemService(NotificationManager::class.java)
        manager.createNotificationChannel(
            NotificationChannel(URGENT, tr("Gate requests and alerts"), NotificationManager.IMPORTANCE_HIGH).apply {
                description = tr("Visitors waiting for your approval, parcels and emergency alerts.")
            },
        )
        manager.createNotificationChannel(
            NotificationChannel(GENERAL, tr("Updates"), NotificationManager.IMPORTANCE_DEFAULT).apply {
                description = tr("Visitor entries and exits, daily help and registration updates.")
            },
        )
    }
}

/** Lets open screens refresh as soon as a push arrives (instead of waiting for the 10-second poll). */
object PushEvents {
    private val events = MutableSharedFlow<String>(extraBufferCapacity = 8)
    val received: SharedFlow<String> = events.asSharedFlow()

    fun emit(eventCode: String) {
        events.tryEmit(eventCode)
    }
}

/** Shows a received push as a system notification that opens the app when tapped. */
object PushNotifier {
    @SuppressLint("MissingPermission")
    fun show(context: Context, title: String, body: String, channel: String, data: Map<String, String>) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU &&
            ContextCompat.checkSelfPermission(context, Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED
        ) {
            return
        }
        val open = Intent(context, MainActivity::class.java).apply {
            flags = Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_SINGLE_TOP
            data.forEach { (key, value) -> putExtra(key, value) }
        }
        val id = data["notificationId"]?.hashCode() ?: System.currentTimeMillis().toInt()
        val notification = NotificationCompat.Builder(context, if (channel == PushChannels.URGENT) PushChannels.URGENT else PushChannels.GENERAL)
            .setSmallIcon(R.drawable.ic_launcher_foreground)
            .setContentTitle(title)
            .setContentText(body)
            .setStyle(NotificationCompat.BigTextStyle().bigText(body))
            .setPriority(if (channel == PushChannels.URGENT) NotificationCompat.PRIORITY_HIGH else NotificationCompat.PRIORITY_DEFAULT)
            .setAutoCancel(true)
            .setContentIntent(PendingIntent.getActivity(context, id, open, PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE))
            .build()
        NotificationManagerCompat.from(context).notify(id, notification)
    }
}

/** Keeps the backend told which phone (Firebase token) and app language this signed-in user has. */
interface PushRegistration {
    /** Registers the current token with the current app language. Call after sign-in and after a language change. */
    fun sync()

    /** Firebase issued a new token for this install. */
    fun onNewToken(token: String)

    /** Stops push to this phone. Call before the session is cleared on sign-out. */
    suspend fun unregister()
}

@Singleton
class FirebasePushRegistration @Inject constructor(
    @ApplicationContext private val context: Context,
    private val api: DwarApi,
    private val executor: ApiCallExecutor,
    private val sessionStore: SessionStore,
) : PushRegistration {
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)

    /** False until app/google-services.json is added and the app rebuilt. */
    private val available: Boolean get() = FirebaseApp.getApps(context).isNotEmpty()

    override fun sync() {
        if (!available || sessionStore.read() == null) return
        scope.launch { currentToken()?.let { register(it) } }
    }

    override fun onNewToken(token: String) {
        if (sessionStore.read() == null) return
        scope.launch { register(token) }
    }

    override suspend fun unregister() {
        if (!available || sessionStore.read() == null) return
        withTimeoutOrNull(UNREGISTER_TIMEOUT_MILLIS) {
            val token = currentToken() ?: return@withTimeoutOrNull
            resultOf { executor.execute { api.unregisterDevice(DeviceTokenRequest(token)) } }
        }
    }

    private suspend fun register(token: String) {
        resultOf { executor.execute { api.registerDevice(DeviceRequest(token, "android", AppText.language.code)) } }
    }

    private suspend fun currentToken(): String? = suspendCancellableCoroutine { cont ->
        FirebaseMessaging.getInstance().token.addOnCompleteListener { task -> cont.resume(if (task.isSuccessful) task.result else null) }
    }

    private companion object {
        const val UNREGISTER_TIMEOUT_MILLIS = 3_000L
    }
}
