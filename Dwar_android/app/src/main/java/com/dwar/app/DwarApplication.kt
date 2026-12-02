package com.dwar.app

import android.app.Application
import com.dwar.app.core.i18n.AppText
import com.dwar.app.core.push.PushChannels
import com.dwar.app.core.push.PushRegistration
import dagger.hilt.android.HiltAndroidApp
import javax.inject.Inject

@HiltAndroidApp
class DwarApplication : Application() {
    @Inject lateinit var pushRegistration: PushRegistration

    override fun onCreate() {
        super.onCreate()
        AppText.init(this)
        PushChannels.create(this)
        // Push notifications are written by the server in the phone's language, so tell it when the language changes.
        AppText.onLanguageChanged = {
            PushChannels.create(this)
            pushRegistration.sync()
        }
    }
}
