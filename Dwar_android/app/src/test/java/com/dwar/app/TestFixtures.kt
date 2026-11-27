package com.dwar.app

import com.dwar.app.core.di.NetworkModule
import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.AuthInterceptor
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.session.Session
import com.dwar.app.core.session.SessionManager
import com.dwar.app.core.session.SessionStore
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.TestDispatcher
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.setMain
import okhttp3.OkHttpClient
import okhttp3.mockwebserver.MockResponse
import okhttp3.mockwebserver.MockWebServer
import org.junit.rules.TestWatcher
import org.junit.runner.Description
import retrofit2.Retrofit
import retrofit2.converter.moshi.MoshiConverterFactory
import java.time.Clock
import java.time.Instant
import java.time.ZoneOffset

val NOW: Instant = Instant.parse("2026-11-24T10:00:00Z")
val fixedClock: Clock = Clock.fixed(NOW, ZoneOffset.UTC)

class InMemorySessionStore(var session: Session? = null) : SessionStore {
    override fun read() = session
    override fun save(session: Session) { this.session = session }
    override fun clear() { session = null }
}

/** Real OkHttp + Retrofit + Moshi stack (same wiring as the app) pointed at a MockWebServer. */
class TestNetwork(val store: InMemorySessionStore = InMemorySessionStore()) {
    val server = MockWebServer().apply { start() }
    val sessionManager = SessionManager(store, fixedClock)
    private val moshi = NetworkModule.moshi()
    val executor = ApiCallExecutor(moshi)
    val api: DwarApi = Retrofit.Builder()
        .baseUrl(server.url("/"))
        .client(OkHttpClient.Builder().addInterceptor(AuthInterceptor(sessionManager)).build())
        .addConverterFactory(MoshiConverterFactory.create(moshi))
        .build()
        .create(DwarApi::class.java)

    fun enqueue(code: Int, body: String) = server.enqueue(MockResponse().setResponseCode(code).setBody(body))
    fun shutdown() = server.shutdown()
}

fun okBody(data: String) = """{"success":true,"data":$data,"message":null,"errors":null}"""
fun failBody(message: String) = """{"success":false,"data":null,"message":"$message","errors":null}"""

const val USER_JSON = """{"id":"u1","email":"resident@dwar.test","roles":["Resident"],"permissions":["RESIDENTS_CREATE"]}"""

@OptIn(ExperimentalCoroutinesApi::class)
class MainDispatcherRule(val dispatcher: TestDispatcher = StandardTestDispatcher()) : TestWatcher() {
    override fun starting(description: Description) = Dispatchers.setMain(dispatcher)
    override fun finished(description: Description) = Dispatchers.resetMain()
}
