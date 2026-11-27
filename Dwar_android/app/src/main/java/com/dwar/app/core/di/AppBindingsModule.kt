package com.dwar.app.core.di

import com.dwar.app.core.security.SecureTokenStore
import com.dwar.app.core.session.SessionStore
import com.dwar.app.feature.auth.data.AuthRepository
import com.dwar.app.feature.auth.data.AuthRepositoryImpl
import com.dwar.app.feature.dropdown.data.DropdownRepository
import com.dwar.app.feature.dropdown.data.DropdownRepositoryImpl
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

    companion object {
        @Provides fun clock(): Clock = Clock.systemUTC()
    }
}
