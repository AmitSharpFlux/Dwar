package com.dwar.app.core.di

import com.dwar.app.core.push.FirebasePushRegistration
import com.dwar.app.core.push.PushRegistration
import com.dwar.app.core.security.SecureTokenStore
import com.dwar.app.core.session.SessionStore
import com.dwar.app.feature.auth.data.AuthRepository
import com.dwar.app.feature.auth.data.AuthRepositoryImpl
import com.dwar.app.feature.billing.BillingRepository
import com.dwar.app.feature.billing.BillingRepositoryImpl
import com.dwar.app.feature.dropdown.data.DropdownRepository
import com.dwar.app.feature.dropdown.data.DropdownRepositoryImpl
import com.dwar.app.feature.files.FilesRepository
import com.dwar.app.feature.files.FilesRepositoryImpl
import com.dwar.app.feature.gate.data.GateRepository
import com.dwar.app.feature.helpdesk.data.HelpdeskRepository
import com.dwar.app.feature.helpdesk.data.HelpdeskRepositoryImpl
import com.dwar.app.feature.gate.data.GateRepositoryImpl
import com.dwar.app.feature.resident.data.ResidentRepository
import com.dwar.app.feature.resident.data.ResidentRepositoryImpl
import dagger.Binds
import dagger.Module
import dagger.Provides
import dagger.hilt.InstallIn
import dagger.hilt.components.SingletonComponent
import java.time.Clock
import javax.inject.Singleton

@Module
@InstallIn(SingletonComponent::class)
abstract class AppBindingsModule {
    @Binds @Singleton abstract fun sessionStore(impl: SecureTokenStore): SessionStore
    @Binds @Singleton abstract fun authRepository(impl: AuthRepositoryImpl): AuthRepository
    @Binds @Singleton abstract fun dropdownRepository(impl: DropdownRepositoryImpl): DropdownRepository
    @Binds @Singleton abstract fun residentRepository(impl: ResidentRepositoryImpl): ResidentRepository
    @Binds @Singleton abstract fun gateRepository(impl: GateRepositoryImpl): GateRepository
    @Binds @Singleton abstract fun billingRepository(impl: BillingRepositoryImpl): BillingRepository
    @Binds @Singleton abstract fun helpdeskRepository(impl: HelpdeskRepositoryImpl): HelpdeskRepository
    @Binds @Singleton abstract fun filesRepository(impl: FilesRepositoryImpl): FilesRepository
    @Binds @Singleton abstract fun pushRegistration(impl: FirebasePushRegistration): PushRegistration

    companion object {
        @Provides fun clock(): Clock = Clock.systemUTC()
    }
}
