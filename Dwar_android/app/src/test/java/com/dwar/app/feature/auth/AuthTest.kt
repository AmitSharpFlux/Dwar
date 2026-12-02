package com.dwar.app.feature.auth

import com.dwar.app.MainDispatcherRule
import com.dwar.app.TestNetwork
import com.dwar.app.USER_JSON
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.CurrentUser
import com.dwar.app.core.session.Session
import com.dwar.app.failBody
import com.dwar.app.feature.auth.data.AuthRepository
import com.dwar.app.feature.auth.data.AuthRepositoryImpl
import com.dwar.app.feature.auth.viewmodel.LoginViewModel
import com.dwar.app.feature.auth.viewmodel.SessionState
import com.dwar.app.feature.auth.viewmodel.SessionViewModel
import com.dwar.app.okBody
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.runTest
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test

class AuthRepositoryTest {
    private val network = TestNetwork()
    private val repository = AuthRepositoryImpl(network.api, network.executor, network.sessionManager)

    @After fun tearDown() = network.shutdown()

    @Test fun `login saves session and loads current user`() = runTest {
        network.enqueue(200, okBody("""{"token":"jwt","expiresAt":"2026-11-24T11:00:00+00:00"}"""))
        network.enqueue(200, okBody(USER_JSON))
        val user = repository.login(" resident@dwar.test ", "secret").getOrThrow()
        assertEquals("u1", user.id)
        assertEquals("jwt", network.store.session?.token)
        val loginBody = network.server.takeRequest().body.readUtf8()
        assertTrue(loginBody.contains("\"email\":\"resident@dwar.test\""))
        assertEquals("Bearer jwt", network.server.takeRequest().getHeader("Authorization"))
    }

    @Test fun `wrong credentials give a clear message and no session`() = runTest {
        network.enqueue(401, failBody("Invalid credentials."))
        val failure = repository.login("resident@dwar.test", "wrong").exceptionOrNull()
        assertEquals("Email or password is incorrect.", failure?.message)
        assertNull(network.store.session)
    }

    @Test fun `session is discarded when loading the user fails after login`() = runTest {
        network.enqueue(200, okBody("""{"token":"jwt","expiresAt":"2026-11-24T11:00:00+00:00"}"""))
        network.enqueue(500, "")
        assertTrue(repository.login("resident@dwar.test", "secret").exceptionOrNull() is ApiFailure.Server)
        assertNull(network.store.session)
    }

    @Test fun `restore without session fails as Unauthorized without calling the API`() = runTest {
        assertTrue(repository.restore().exceptionOrNull() is ApiFailure.Unauthorized)
        assertEquals(0, network.server.requestCount)
    }

    @Test fun `restore with expired session fails and clears it`() = runTest {
        network.store.session = Session("old", "2026-11-24T09:00:00+00:00")
        assertTrue(repository.restore().exceptionOrNull() is ApiFailure.Unauthorized)
        assertNull(network.store.session)
        assertEquals(0, network.server.requestCount)
    }

    @Test fun `restore with valid session loads user`() = runTest {
        network.store.session = Session("jwt", "2026-11-24T11:00:00+00:00")
        network.enqueue(200, okBody(USER_JSON))
        assertEquals("u1", repository.restore().getOrThrow().id)
    }
}

private class FakeAuthRepository(
    var loginResult: Result<CurrentUser> = Result.success(user),
    var restoreResult: Result<CurrentUser> = Result.failure(ApiFailure.Unauthorized()),
) : AuthRepository {
    var loginCalls = 0
    var loggedOut = false
    override suspend fun login(email: String, password: String) = loginResult.also { loginCalls++ }
    override suspend fun restore() = restoreResult
    override fun logout() { loggedOut = true }

    companion object {
        val user = CurrentUser("u1", "resident@dwar.test", listOf("Resident"), emptyList())
    }
}

class LoginViewModelTest {
    @get:Rule val main = MainDispatcherRule()

    @Test fun `validates email and password before calling the API`() = runTest(main.dispatcher) {
        val repository = FakeAuthRepository()
        val viewModel = LoginViewModel(repository)
        viewModel.onEmailChange("not-an-email")
        viewModel.submit()
        assertEquals("Enter a valid email address.", viewModel.state.value.emailError)
        assertEquals("Enter your password.", viewModel.state.value.passwordError)
        assertEquals(0, repository.loginCalls)
    }

    @Test fun `successful login exposes the user and clears the password`() = runTest(main.dispatcher) {
        val viewModel = LoginViewModel(FakeAuthRepository())
        viewModel.onEmailChange("resident@dwar.test")
        viewModel.onPasswordChange("secret")
        viewModel.submit()
        assertTrue(viewModel.state.value.isSubmitting)
        advanceUntilIdle()
        assertEquals("u1", viewModel.state.value.signedInUser?.id)
        assertEquals("", viewModel.state.value.password)
        assertTrue(!viewModel.state.value.isSubmitting)
    }

    @Test fun `failed login shows the error`() = runTest(main.dispatcher) {
        val viewModel = LoginViewModel(FakeAuthRepository(loginResult = Result.failure(ApiFailure.Network())))
        viewModel.onEmailChange("resident@dwar.test")
        viewModel.onPasswordChange("secret")
        viewModel.submit()
        advanceUntilIdle()
        assertEquals(ApiFailure.Network().message, viewModel.state.value.errorMessage)
        assertNull(viewModel.state.value.signedInUser)
    }
}

class SessionViewModelTest {
    @get:Rule val main = MainDispatcherRule()
    private val network = TestNetwork()

    @After fun tearDown() = network.shutdown()

    @Test fun `restores a valid session on launch`() = runTest(main.dispatcher) {
        val viewModel = SessionViewModel(FakeAuthRepository(restoreResult = Result.success(FakeAuthRepository.user)), network.sessionManager, NoPush)
        advanceUntilIdle()
        assertTrue(viewModel.state.value is SessionState.SignedIn)
    }

    @Test fun `offline restore offers retry instead of signing out`() = runTest(main.dispatcher) {
        val viewModel = SessionViewModel(FakeAuthRepository(restoreResult = Result.failure(ApiFailure.Network())), network.sessionManager, NoPush)
        advanceUntilIdle()
        assertTrue(viewModel.state.value is SessionState.RestoreFailed)
    }

    @Test fun `token expiry while signed in returns to login with a notice`() = runTest(main.dispatcher) {
        val viewModel = SessionViewModel(FakeAuthRepository(restoreResult = Result.success(FakeAuthRepository.user)), network.sessionManager, NoPush)
        advanceUntilIdle()
        network.sessionManager.expire()
        advanceUntilIdle()
        val state = viewModel.state.value
        assertTrue(state is SessionState.SignedOut)
        assertEquals(SessionViewModel.SESSION_EXPIRED_NOTICE, (state as SessionState.SignedOut).notice)
    }

    @Test fun `logout clears the session`() = runTest(main.dispatcher) {
        val repository = FakeAuthRepository(restoreResult = Result.success(FakeAuthRepository.user))
        val viewModel = SessionViewModel(repository, network.sessionManager, NoPush)
        advanceUntilIdle()
        viewModel.logout()
        advanceUntilIdle()
        assertTrue(repository.loggedOut)
        assertNotNull(viewModel.state.value as? SessionState.SignedOut)
    }

    @Test fun `push is registered on sign-in and unregistered before the session is cleared`() = runTest(main.dispatcher) {
        val repository = FakeAuthRepository(restoreResult = Result.success(FakeAuthRepository.user))
        val events = mutableListOf<String>()
        val push = object : com.dwar.app.core.push.PushRegistration {
            override fun sync() { events += "sync" }
            override fun onNewToken(token: String) = Unit
            override suspend fun unregister() { events += if (repository.loggedOut) "unregister-too-late" else "unregister" }
        }
        val viewModel = SessionViewModel(repository, network.sessionManager, push)
        advanceUntilIdle()
        viewModel.logout()
        advanceUntilIdle()
        assertEquals(listOf("sync", "unregister"), events)
        assertTrue(repository.loggedOut)
    }
}

/** Push is not part of these tests. */
object NoPush : com.dwar.app.core.push.PushRegistration {
    override fun sync() = Unit
    override fun onNewToken(token: String) = Unit
    override suspend fun unregister() = Unit
}
