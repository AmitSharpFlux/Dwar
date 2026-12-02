package com.dwar.app.feature.gate

import com.dwar.app.MainDispatcherRule
import com.dwar.app.core.network.AlertRequest
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.AppNotification
import com.dwar.app.core.network.Attendance
import com.dwar.app.core.network.CodeMatch
import com.dwar.app.core.network.DailyHelp
import com.dwar.app.core.network.GateAlert
import com.dwar.app.core.network.GateCommunity
import com.dwar.app.core.network.GatePass
import com.dwar.app.core.network.GateUnit
import com.dwar.app.core.network.GateVisit
import com.dwar.app.core.network.HelpToggle
import com.dwar.app.core.network.MyDailyHelpRequest
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.PassRequest
import com.dwar.app.core.network.Vehicle
import com.dwar.app.core.network.VehicleRequest
import com.dwar.app.core.network.WalkInRequest
import com.dwar.app.feature.gate.data.GateRepository
import com.dwar.app.feature.gate.viewmodel.DailyHelpViewModel
import com.dwar.app.feature.gate.viewmodel.GuardViewModel
import com.dwar.app.feature.gate.viewmodel.PassField
import com.dwar.app.feature.gate.viewmodel.PassValidity
import com.dwar.app.feature.gate.viewmodel.PassesViewModel
import com.dwar.app.feature.gate.viewmodel.ResidentGateViewModel
import com.dwar.app.feature.gate.viewmodel.WalkInField
import com.dwar.app.feature.gate.viewmodel.WalkInViewModel
import com.dwar.app.feature.gate.viewmodel.passWindow
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import java.time.Clock
import java.time.Instant
import java.time.LocalDateTime
import java.time.OffsetDateTime
import java.time.ZoneId

private val heights = GateCommunity("o1", "Sunrise", "c1", "Sunrise Heights")
private val gardens = GateCommunity("o1", "Sunrise", "c2", "Sunrise Gardens")
internal val a101 = GateUnit("u1", "c1", "o1", "A-101", "Tower A", "Tower A · A-101", 2)
private val empty = GateUnit("u2", "c1", "o1", "B-202", null, "B-202", 0)

private fun visit(id: String, status: String = "PENDING_APPROVAL", notified: Int = 2) =
    GateVisit(id, "u1", "Tower A · A-101", "GUEST", "Rahul", null, null, null, 1, status, "WALK_IN", "2026-11-27T09:00:00Z", null, null, null, null, null, null, false, notified)

private fun pass(id: String = "p1") = GatePass(id, "u1", "Tower A · A-101", "GUEST", "Meera", null, null, "123456", "2026-11-27T09:00:00Z", "2026-11-27T18:00:00Z", 1, 0, "ACTIVE")

private val maid = DailyHelp("h1", "Lakshmi", null, "MAID", "654321", emptyList(), false, null, true)

/** In-memory gate API: records calls and returns queued results. */
internal class FakeGateRepository : GateRepository {
    var communities: Result<List<GateCommunity>> = Result.success(listOf(heights, gardens))
    var verifyResult: Result<CodeMatch> = Result.success(CodeMatch("PASS", pass(), null, null))
    var walkInResult: Result<GateVisit> = Result.success(visit("v1"))
    var decisionResult: Result<GateVisit>? = null
    var helperResult: Result<DailyHelp> = Result.success(maid)
    var createdPass: PassRequest? = null
    var lastWalkIn: WalkInRequest? = null
    var lastDenyReason: String? = null
    val calls = mutableListOf<String>()

    override suspend fun guardCommunities() = communities
    override suspend fun units(community: GateCommunity, search: String, page: Int) = Result.success(PagedResult(listOf(a101, empty), 2, page, 20))
    override suspend fun active(community: GateCommunity) = Result.success(listOf(visit("v1"))).also { calls += "active:${community.communityId}" }
    override suspend fun walkIn(request: WalkInRequest) = walkInResult.also { lastWalkIn = request }
    override suspend fun checkIn(community: GateCommunity, visitId: String, confirmedByPhone: Boolean) =
        Result.success(visit(visitId, "CHECKED_IN")).also { calls += "checkIn:$visitId:$confirmedByPhone" }
    override suspend fun checkOut(community: GateCommunity, visitId: String) = Result.success(visit(visitId, "CHECKED_OUT"))
    override suspend fun collect(community: GateCommunity, visitId: String, code: String) = Result.success(visit(visitId, "COLLECTED")).also { calls += "collect:$code" }
    override suspend fun verifyCode(community: GateCommunity, code: String) = verifyResult.also { calls += "verify:$code" }
    override suspend fun passCheckIn(community: GateCommunity, passId: String, guestCount: Int) =
        Result.success(visit("v9", "CHECKED_IN")).also { calls += "passIn:$passId:$guestCount" }
    override suspend fun toggleHelp(community: GateCommunity, helpId: String) = Result.success(HelpToggle(maid, "entered"))
    override suspend fun helpersInside(community: GateCommunity) = Result.success(emptyList<DailyHelp>())
    override suspend fun findVehicle(community: GateCommunity, number: String) = Result.success(emptyList<Vehicle>())
    override suspend fun openAlerts(community: GateCommunity) = Result.success(emptyList<GateAlert>())
    override suspend fun acknowledgeAlert(community: GateCommunity, alertId: String) = Result.failure<GateAlert>(ApiFailure.Rejected("This alert is already acknowledged."))
    override suspend fun resolveAlert(community: GateCommunity, alertId: String) = Result.failure<GateAlert>(ApiFailure.Network())

    override suspend fun myUnits() = Result.success(listOf(a101))
    override suspend fun myVisits(pendingOnly: Boolean, page: Int) = Result.success(PagedResult(listOf(visit("v1")), 1, page, 20))
    override suspend fun approve(visitId: String) = decisionResult ?: Result.success(visit(visitId, "APPROVED"))
    override suspend fun deny(visitId: String, reason: String?) = (decisionResult ?: Result.success(visit(visitId, "DENIED"))).also { lastDenyReason = reason }
    override suspend fun myPasses(page: Int) = Result.success(PagedResult(emptyList<GatePass>(), 0, page, 20))
    override suspend fun createPass(request: PassRequest) = Result.success(pass("p2")).also { createdPass = request }
    override suspend fun cancelPass(passId: String) = Result.success(pass(passId).copy(status = "CANCELLED"))
    override suspend fun myHelpers() = Result.success(emptyList<DailyHelp>())
    override suspend fun addHelper(request: MyDailyHelpRequest) = helperResult.also { calls += "addHelper:${request.phone}" }
    override suspend fun removeHelper(helpId: String, unitId: String) = Result.success(Unit)
    override suspend fun helperAttendance(helpId: String) = Result.success(emptyList<Attendance>())
    override suspend fun myVehicles() = Result.success(emptyList<Vehicle>())
    override suspend fun addVehicle(request: VehicleRequest) = Result.success(Vehicle("x", request.unitId, "A-101", request.registrationNumber, request.vehicleType, null))
    override suspend fun removeVehicle(vehicleId: String) = Result.success(Unit)
    override suspend fun myAlerts() = Result.success(emptyList<GateAlert>())
    override suspend fun raiseAlert(request: AlertRequest) = Result.success(GateAlert("a1", null, null, request.alertType, request.message, "OPEN", "2026-11-27T09:00:00Z", null, null)).also { calls += "alert:${request.alertType}" }
    override suspend fun notifications(page: Int) = Result.success(PagedResult(emptyList<AppNotification>(), 0, page, 20))
    override suspend fun unreadCount() = Result.success(3)
    override suspend fun markRead(notificationId: String) = Result.success(Unit)
    override suspend fun markAllRead() = Result.success(Unit)
}

class PassWindowTest {
    private val zone = ZoneId.of("Asia/Kolkata")
    private val clock = Clock.fixed(LocalDateTime.of(2026, 11, 27, 15, 30).atZone(zone).toInstant(), zone)

    private fun local(t: OffsetDateTime) = t.atZoneSameInstant(zone).toLocalDateTime()

    @Test fun `next 4 hours starts now`() {
        val (from, until) = passWindow(PassValidity.Next4Hours, clock, zone)
        assertEquals(LocalDateTime.of(2026, 11, 27, 15, 30), local(from))
        assertEquals(LocalDateTime.of(2026, 11, 27, 19, 30), local(until))
    }

    @Test fun `today runs until the end of the local day`() {
        val (_, until) = passWindow(PassValidity.Today, clock, zone)
        assertEquals(LocalDateTime.of(2026, 11, 27, 23, 59, 59, 999_999_999), local(until))
    }

    @Test fun `tomorrow is the whole next local day`() {
        val (from, until) = passWindow(PassValidity.Tomorrow, clock, zone)
        assertEquals(LocalDateTime.of(2026, 11, 28, 0, 0), local(from))
        assertEquals(28, local(until).dayOfMonth)
    }

    @Test fun `next 7 days ends seven days later`() {
        val (_, until) = passWindow(PassValidity.Next7Days, clock, zone)
        assertEquals(LocalDateTime.of(2026, 12, 4, 23, 59, 59, 999_999_999), local(until))
    }
}

class GuardViewModelTest {
    @get:Rule val main = MainDispatcherRule()

    @Test fun `opens the first community and loads the gate`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = GuardViewModel(repo)
        advanceUntilIdle()
        assertEquals(heights, vm.state.value.community)
        assertEquals(1, vm.state.value.active.size)
        vm.selectCommunity(gardens); advanceUntilIdle()
        assertTrue("active:c2" in repo.calls)
    }

    @Test fun `a guard without a community is told so`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository().apply { communities = Result.success(emptyList()) }
        val vm = GuardViewModel(repo)
        advanceUntilIdle()
        assertEquals(GuardViewModel.NO_COMMUNITY, vm.state.value.loadError)
    }

    @Test fun `code must have six digits before it is checked`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = GuardViewModel(repo); advanceUntilIdle()
        vm.onCodeChange("12a3"); vm.verifyCode(); advanceUntilIdle()
        assertEquals("123", vm.state.value.code)
        assertEquals("Enter the 6-digit code.", vm.state.value.notice)
        assertFalse(repo.calls.any { it.startsWith("verify") })
    }

    @Test fun `valid pass code lets the visitor in and clears the code`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = GuardViewModel(repo); advanceUntilIdle()
        vm.onCodeChange("123456"); vm.verifyCode(); advanceUntilIdle()
        assertEquals("PASS", vm.state.value.codeMatch?.kind)
        vm.letInWithPass(3); advanceUntilIdle()
        assertTrue("passIn:p1:3" in repo.calls)
        assertEquals("", vm.state.value.code)
        assertNull(vm.state.value.codeMatch)
        assertEquals("Visitor checked in.", vm.state.value.notice)
    }

    @Test fun `unknown code shows the server message`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository().apply { verifyResult = Result.failure(ApiFailure.NotFound("No pass, daily help or parcel has this code.")) }
        val vm = GuardViewModel(repo); advanceUntilIdle()
        vm.onCodeChange("000001"); vm.verifyCode(); advanceUntilIdle()
        assertEquals("No pass, daily help or parcel has this code.", vm.state.value.notice)
        assertNull(vm.state.value.codeMatch)
    }

    @Test fun `parcel hand-over sends the typed code`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository().apply { verifyResult = Result.success(CodeMatch("PARCEL", null, null, visit("v5", "AT_GATE"))) }
        val vm = GuardViewModel(repo); advanceUntilIdle()
        vm.onCodeChange("777777"); vm.verifyCode(); advanceUntilIdle()
        vm.handOverParcel(); advanceUntilIdle()
        assertTrue("collect:777777" in repo.calls)
    }

    @Test fun `phone confirmation is passed on and failures are shown`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = GuardViewModel(repo); advanceUntilIdle()
        vm.checkIn("v1", confirmedByPhone = true); advanceUntilIdle()
        assertTrue("checkIn:v1:true" in repo.calls)
        vm.acknowledge("a1"); advanceUntilIdle()
        assertEquals("This alert is already acknowledged.", vm.state.value.notice)
        assertTrue(vm.state.value.busy.isEmpty())
    }
}

class WalkInViewModelTest {
    @get:Rule val main = MainDispatcherRule()

    @Test fun `flat and name are required, phone must be valid`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = WalkInViewModel(repo).apply { bind(heights) }
        vm.onPhone("12ab"); vm.submit(); advanceUntilIdle()
        assertEquals(setOf(WalkInField.Unit, WalkInField.Name, WalkInField.Phone), vm.state.value.errors.keys)
        assertNull(repo.lastWalkIn)
    }

    @Test fun `only deliveries can be left at the gate`() = runTest(main.dispatcher) {
        val vm = WalkInViewModel(FakeGateRepository()).apply { bind(heights) }
        vm.onLeaveAtGate(true)
        assertFalse(vm.state.value.leaveAtGate)
        vm.onType("DELIVERY"); vm.onLeaveAtGate(true)
        assertTrue(vm.state.value.leaveAtGate)
        vm.onType("GUEST")
        assertFalse(vm.state.value.leaveAtGate)
    }

    @Test fun `submits the visitor and warns when nobody in the flat uses the app`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository().apply { walkInResult = Result.success(visit("v1", notified = 0)) }
        val vm = WalkInViewModel(repo).apply { bind(heights) }
        vm.onUnit(empty); vm.onName("  Rahul  "); vm.onVehicle("mh12ab1234"); vm.onGuests(99)
        vm.submit(); advanceUntilIdle()
        val sent = repo.lastWalkIn!!
        assertEquals("u2", sent.unitId)
        assertEquals("Rahul", sent.visitorName)
        assertEquals("MH12AB1234", sent.vehicleNumber)
        assertEquals(50, sent.guestCount)
        assertEquals("Visitor recorded. Nobody in this flat uses the app: call the resident.", vm.state.value.done)
    }
}

class ResidentGateViewModelTest {
    @get:Rule val main = MainDispatcherRule()

    @Test fun `refresh loads waiting visitors and the unread count`() = runTest(main.dispatcher) {
        val vm = ResidentGateViewModel(FakeGateRepository())
        vm.refresh(); advanceUntilIdle()
        assertEquals(1, vm.state.value.waiting.size)
        assertEquals(3, vm.state.value.unread)
    }

    @Test fun `approve and deny report the outcome`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = ResidentGateViewModel(repo)
        vm.approve("v1"); advanceUntilIdle()
        assertEquals("Visitor approved. The guard will let them in.", vm.state.value.notice)
        vm.deny("v1", "Not expecting anyone"); advanceUntilIdle()
        assertEquals("Visitor denied. The guard has been told.", vm.state.value.notice)
        assertEquals("Not expecting anyone", repo.lastDenyReason)
    }

    @Test fun `a decision someone else already made shows the server message`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository().apply { decisionResult = Result.failure(ApiFailure.Rejected("Someone in your flat already approved this visitor.")) }
        val vm = ResidentGateViewModel(repo)
        vm.approve("v1"); advanceUntilIdle()
        assertEquals("Someone in your flat already approved this visitor.", vm.state.value.notice)
        assertTrue(vm.state.value.busy.isEmpty())
    }

    @Test fun `sos sends the chosen alert type`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = ResidentGateViewModel(repo)
        vm.raiseAlert("MEDICAL", "  "); advanceUntilIdle()
        assertTrue("alert:MEDICAL" in repo.calls)
        assertEquals("Alert sent to security.", vm.state.value.notice)
    }
}

class PassesAndDailyHelpViewModelTest {
    @get:Rule val main = MainDispatcherRule()
    private val clock = Clock.fixed(Instant.parse("2026-11-27T10:00:00Z"), ZoneId.of("UTC"))

    @Test fun `pass needs a name and sends the chosen window`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = PassesViewModel(repo, clock); advanceUntilIdle()
        assertEquals("u1", vm.state.value.unitId)
        vm.create(); advanceUntilIdle()
        assertTrue(PassField.Name in vm.state.value.errors)
        vm.onName("Meera"); vm.onValidity(PassValidity.Next4Hours); vm.onMaxEntries(2)
        vm.create(); advanceUntilIdle()
        val sent = repo.createdPass!!
        assertEquals(2, sent.maxEntries)
        assertEquals(4, java.time.Duration.between(OffsetDateTime.parse(sent.validFrom), OffsetDateTime.parse(sent.validUntil)).toHours())
        assertNotNull(vm.state.value.created)
        assertEquals("", vm.state.value.name)
    }

    @Test fun `daily help validates the phone before saving`() = runTest(main.dispatcher) {
        val repo = FakeGateRepository()
        val vm = DailyHelpViewModel(repo); advanceUntilIdle()
        vm.onName("Lakshmi"); vm.onPhone("98"); vm.add(); advanceUntilIdle()
        assertEquals("Enter a valid phone number.", vm.state.value.phoneError)
        vm.onPhone("+919800011111"); vm.add(); advanceUntilIdle()
        assertTrue("addHelper:+919800011111" in repo.calls)
        assertEquals(listOf("h1"), vm.state.value.helpers.map { it.id })
    }
}
