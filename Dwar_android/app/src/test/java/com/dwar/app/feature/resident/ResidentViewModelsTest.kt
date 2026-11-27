package com.dwar.app.feature.resident

import com.dwar.app.MainDispatcherRule
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.CommunityScope
import com.dwar.app.core.network.MobileCommunity
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.ResidentOverview
import com.dwar.app.core.network.ResidentProfile
import com.dwar.app.core.network.ResidentRegistrationRequest
import com.dwar.app.feature.resident.data.ResidentRepository
import com.dwar.app.feature.resident.viewmodel.CommunityRegistrationViewModel
import com.dwar.app.feature.resident.viewmodel.DashboardContent
import com.dwar.app.feature.resident.viewmodel.RegistrationField
import com.dwar.app.feature.resident.viewmodel.ResidentDashboardViewModel
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test

private val profile = ResidentProfile("r1", "Asha", "Rao", null, null, "t1", "REJECTED")
private val rejectedScope = CommunityScope("s1", "o1", "Org", "c1", "Green Park", "REJECTED", "Missing proof", null, null, listOf("RESUBMIT"))
private val overview = ResidentOverview(profile, emptyList(), listOf(rejectedScope), emptyList())
private val community = MobileCommunity("o1", "Org", "c1", "Green Park")

private class FakeResidentRepository : ResidentRepository {
    val overviewResults = ArrayDeque<Result<ResidentOverview>>()
    var resubmitResult: Result<Unit> = Result.success(Unit)
    var registerResult: Result<ResidentProfile> = Result.success(profile)
    var lastRegistration: ResidentRegistrationRequest? = null
    val resubmitted = mutableListOf<String>()

    override suspend fun overview() = overviewResults.removeFirstOrNull() ?: Result.success(overview)
    override suspend fun availableCommunities(search: String?, page: Int) = Result.success(PagedResult(listOf(community), 1, page, 20))
    override suspend fun register(request: ResidentRegistrationRequest) = registerResult.also { lastRegistration = request }
    override suspend fun resubmit(scopeId: String) = resubmitResult.also { resubmitted += scopeId }
}

class ResidentDashboardViewModelTest {
    @get:Rule val main = MainDispatcherRule()

    @Test fun `shows overview when profile exists`() = runTest(main.dispatcher) {
        val viewModel = ResidentDashboardViewModel(FakeResidentRepository())
        assertEquals(DashboardContent.Loading, viewModel.state.value.content)
        advanceUntilIdle()
        assertEquals(DashboardContent.Loaded(overview), viewModel.state.value.content)
    }

    @Test fun `404 means the resident must register`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository().apply { overviewResults += Result.failure(ApiFailure.NotFound("No resident profile exists.")) }
        val viewModel = ResidentDashboardViewModel(repository)
        advanceUntilIdle()
        assertEquals(DashboardContent.NotRegistered, viewModel.state.value.content)
    }

    @Test fun `offline first load shows a retryable error`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository().apply { overviewResults += Result.failure(ApiFailure.Network()) }
        val viewModel = ResidentDashboardViewModel(repository)
        advanceUntilIdle()
        assertTrue(viewModel.state.value.content is DashboardContent.Failed)
        viewModel.refresh(); advanceUntilIdle()
        assertTrue(viewModel.state.value.content is DashboardContent.Loaded)
    }

    @Test fun `failed refresh keeps existing data and shows a notice`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository()
        val viewModel = ResidentDashboardViewModel(repository)
        advanceUntilIdle()
        repository.overviewResults += Result.failure(ApiFailure.Network())
        viewModel.refresh(); advanceUntilIdle()
        assertTrue(viewModel.state.value.content is DashboardContent.Loaded)
        assertEquals(ApiFailure.Network().message, viewModel.state.value.notice)
    }

    @Test fun `resubmit calls the API, reports and reloads`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository()
        val viewModel = ResidentDashboardViewModel(repository)
        advanceUntilIdle()
        viewModel.resubmit("s1")
        assertTrue("s1" in viewModel.state.value.resubmittingScopeIds)
        viewModel.resubmit("s1")
        advanceUntilIdle()
        assertEquals(listOf("s1"), repository.resubmitted)
        assertTrue(viewModel.state.value.resubmittingScopeIds.isEmpty())
        assertEquals("Registration resubmitted for review.", viewModel.state.value.notice)
    }

    @Test fun `resubmit conflict shows the server message`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository().apply { resubmitResult = Result.failure(ApiFailure.Rejected("Registration cannot be resubmitted.")) }
        val viewModel = ResidentDashboardViewModel(repository)
        advanceUntilIdle()
        viewModel.resubmit("s1"); advanceUntilIdle()
        assertEquals("Registration cannot be resubmitted.", viewModel.state.value.notice)
    }
}

class CommunityRegistrationViewModelTest {
    @get:Rule val main = MainDispatcherRule()

    @Test fun `loads communities from the API`() = runTest(main.dispatcher) {
        val viewModel = CommunityRegistrationViewModel(FakeResidentRepository())
        advanceUntilIdle()
        assertEquals(listOf(community), viewModel.communities.value.items)
    }

    @Test fun `required fields and phone format are validated`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository()
        val viewModel = CommunityRegistrationViewModel(repository)
        viewModel.onPhoneChange("98765")
        viewModel.onEmailChange("bad")
        viewModel.submit()
        val errors = viewModel.state.value.fieldErrors
        assertEquals(
            setOf(RegistrationField.Community, RegistrationField.FirstName, RegistrationField.LastName, RegistrationField.Email, RegistrationField.Phone, RegistrationField.ResidentType),
            errors.keys,
        )
        assertNull(repository.lastRegistration)
        viewModel.onFirstNameChange("Asha")
        assertTrue(RegistrationField.FirstName !in viewModel.state.value.fieldErrors)
    }

    @Test fun `valid form submits the backend contract`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository()
        val viewModel = CommunityRegistrationViewModel(repository)
        viewModel.onCommunitySelected(community)
        viewModel.onFirstNameChange(" Asha ")
        viewModel.onLastNameChange("Rao")
        viewModel.onPhoneChange("+91 98765 43210")
        viewModel.onResidentTypeSelected("t1")
        viewModel.submit(); advanceUntilIdle()
        assertEquals(
            ResidentRegistrationRequest("o1", "c1", "Asha", "Rao", null, "+919876543210", "t1"),
            repository.lastRegistration,
        )
        assertTrue(viewModel.state.value.submitted)
    }

    @Test fun `server rejection is shown and form stays editable`() = runTest(main.dispatcher) {
        val repository = FakeResidentRepository().apply { registerResult = Result.failure(ApiFailure.Forbidden()) }
        val viewModel = CommunityRegistrationViewModel(repository)
        viewModel.onCommunitySelected(community)
        viewModel.onFirstNameChange("Asha")
        viewModel.onLastNameChange("Rao")
        viewModel.onResidentTypeSelected("t1")
        viewModel.submit(); advanceUntilIdle()
        assertEquals(ApiFailure.Forbidden().message, viewModel.state.value.submitError)
        assertTrue(!viewModel.state.value.isSubmitting && !viewModel.state.value.submitted)
    }
}
