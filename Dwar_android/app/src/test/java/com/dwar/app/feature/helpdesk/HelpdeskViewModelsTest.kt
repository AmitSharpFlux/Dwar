package com.dwar.app.feature.helpdesk

import androidx.lifecycle.SavedStateHandle
import com.dwar.app.MainDispatcherRule
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.MyTicketRequest
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.Ticket
import com.dwar.app.core.network.TicketActions
import com.dwar.app.core.network.TicketDetail
import com.dwar.app.feature.gate.FakeGateRepository
import com.dwar.app.feature.helpdesk.data.HelpdeskRepository
import com.dwar.app.feature.helpdesk.viewmodel.HelpdeskListViewModel
import com.dwar.app.feature.helpdesk.viewmodel.NewTicketViewModel
import com.dwar.app.feature.helpdesk.viewmodel.TicketField
import com.dwar.app.feature.helpdesk.viewmodel.TicketViewModel
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test

private fun ticket(status: String = "OPEN", rating: Int? = null) =
    Ticket("t1", 7, "u1", "Tower A · A-101", false, "PLUMBING", "Tap leaking", "NORMAL", status, "Priya", "2026-12-02T09:00:00Z",
        "2026-12-05T09:00:00Z", false, null, null, 0, rating, null, "2026-12-02T09:00:00Z")

private fun detail(status: String = "OPEN", canConfirm: Boolean = false, canRate: Boolean = false) =
    TicketDetail(ticket(status), "Drips all night.", emptyList(), emptyList(), TicketActions(true, status == "OPEN", canConfirm, canConfirm, canRate))

private class FakeHelpdeskRepository : HelpdeskRepository {
    val calls = mutableListOf<String>()
    var created: MyTicketRequest? = null
    var next: Result<TicketDetail> = Result.success(detail())

    override suspend fun tickets(activeOnly: Boolean, page: Int) = Result.success(PagedResult(listOf(ticket()), 1, page, 20))
    override suspend fun ticket(id: String) = Result.success(detail()).also { calls += "get:$id" }
    override suspend fun create(request: MyTicketRequest) = next.also { created = request; calls += "create" }
    override suspend fun comment(id: String, body: String, attachmentFileIds: List<String>) = next.also { calls += "comment:$body" }
    override suspend fun cancel(id: String) = next.also { calls += "cancel" }
    override suspend fun confirm(id: String) = next.also { calls += "confirm" }
    override suspend fun reopen(id: String, reason: String) = next.also { calls += "reopen:$reason" }
    override suspend fun rate(id: String, rating: Int, comment: String?) = next.also { calls += "rate:$rating" }
}

class HelpdeskViewModelsTest {
    @get:Rule val main = MainDispatcherRule()

    @Test
    fun list_loadsMyTickets() = runTest {
        val vm = HelpdeskListViewModel(FakeHelpdeskRepository()); advanceUntilIdle()
        assertEquals(listOf("t1"), vm.state.value.items.map { it.id })
    }

    @Test
    fun newTicket_validatesThenSendsTheRequestForMyFlat() = runTest {
        val repo = FakeHelpdeskRepository()
        val vm = NewTicketViewModel(FakeGateRepository(), repo); advanceUntilIdle()
        assertEquals("u1", vm.state.value.unitId)

        vm.submit(); advanceUntilIdle()
        assertEquals(setOf(TicketField.Title, TicketField.Description), vm.state.value.errors.keys)
        assertNull(repo.created)

        vm.onCategory("LIFT")
        vm.onTitle("Lift stuck on 3rd floor")
        vm.onDescription("Since this morning.")
        vm.onUrgent(true)
        vm.submit(); advanceUntilIdle()
        val sent = repo.created!!
        assertEquals("LIFT", sent.category)
        assertTrue("A lift problem is a common-area ticket", sent.isCommonArea)
        assertTrue(sent.urgent)
        assertEquals(emptyList<String>(), sent.attachmentFileIds)
        assertNotNull(vm.state.value.created)
    }

    @Test
    fun newTicket_showsTheServerError() = runTest {
        val repo = FakeHelpdeskRepository().apply { next = Result.failure(ApiFailure.Rejected("You have raised many tickets today. Try again tomorrow.")) }
        val vm = NewTicketViewModel(FakeGateRepository(), repo); advanceUntilIdle()
        vm.onTitle("Tap"); vm.onDescription("Leaks")
        vm.submit(); advanceUntilIdle()
        assertEquals("You have raised many tickets today. Try again tomorrow.", vm.state.value.error)
        assertNull(vm.state.value.created)
    }

    @Test
    fun ticket_replyIsSent_AndPutBackWhenSendingFails() = runTest {
        val repo = FakeHelpdeskRepository()
        val vm = TicketViewModel(SavedStateHandle(mapOf("id" to "t1")), repo); advanceUntilIdle()
        assertEquals("Tap leaking", vm.state.value.detail?.ticket?.title)

        vm.onReply("  Please come after 6pm  ")
        vm.sendReply(); advanceUntilIdle()
        assertTrue("comment:Please come after 6pm" in repo.calls)
        assertEquals("", vm.state.value.reply)
        assertEquals("Reply sent.", vm.state.value.notice)

        repo.next = Result.failure(ApiFailure.Network())
        vm.onReply("Still waiting")
        vm.sendReply(); advanceUntilIdle()
        assertEquals("Still waiting", vm.state.value.reply)
        assertEquals("Can't reach Dwar. Check your connection and try again.", vm.state.value.notice)
    }

    @Test
    fun ticket_confirmReopenAndRate_updateTheTicket() = runTest {
        val repo = FakeHelpdeskRepository().apply { next = Result.success(detail("CLOSED", canRate = true)) }
        val vm = TicketViewModel(SavedStateHandle(mapOf("id" to "t1")), repo); advanceUntilIdle()
        vm.confirm(); advanceUntilIdle()
        assertEquals("CLOSED", vm.state.value.detail?.ticket?.status)
        vm.rate(5, "  "); advanceUntilIdle()
        vm.reopen("  Leaking again "); advanceUntilIdle()
        assertEquals(listOf("get:t1", "confirm", "rate:5", "reopen:Leaking again"), repo.calls)
    }
}
