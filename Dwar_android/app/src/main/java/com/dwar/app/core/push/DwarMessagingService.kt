package com.dwar.app.core.push

import com.google.firebase.messaging.FirebaseMessagingService
import com.google.firebase.messaging.RemoteMessage
import dagger.hilt.android.AndroidEntryPoint
import javax.inject.Inject

/**
 * Receives Firebase messages. The server already writes the title and text in the language chosen in the app.
 * When the app is in the background Android shows the notification itself; this service handles the app-open case
 * and new tokens.
 */
@AndroidEntryPoint
class DwarMessagingService : FirebaseMessagingService() {
    @Inject lateinit var registration: PushRegistration

    override fun onNewToken(token: String) = registration.onNewToken(token)

    override fun onMessageReceived(message: RemoteMessage) {
        val title = message.notification?.title ?: message.data["title"] ?: return
        val body = message.notification?.body ?: message.data["body"].orEmpty()
        val channel = message.notification?.channelId ?: PushChannels.GENERAL
        PushNotifier.show(this, title, body, channel, message.data)
        PushEvents.emit(message.data["eventCode"].orEmpty())
    }
}
