package com.dwar.app.feature.gate.data

import com.dwar.app.core.i18n.AppText
import com.dwar.app.core.network.AlertRequest
import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.AppNotification
import com.dwar.app.core.network.Attendance
import com.dwar.app.core.network.CheckInRequest
import com.dwar.app.core.network.CodeMatch
import com.dwar.app.core.network.CodeRequest
import com.dwar.app.core.network.DailyHelp
import com.dwar.app.core.network.DecisionRequest
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.GateAlert
import com.dwar.app.core.network.GateCommunity
import com.dwar.app.core.network.GatePass
import com.dwar.app.core.network.GateUnit
import com.dwar.app.core.network.GateVisit
import com.dwar.app.core.network.HelpToggle
import com.dwar.app.core.network.MyDailyHelpRequest
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.PassCheckInRequest
import com.dwar.app.core.network.PassRequest
import com.dwar.app.core.network.ScopeRequest
import com.dwar.app.core.network.Vehicle
import com.dwar.app.core.network.VehicleRequest
import com.dwar.app.core.network.WalkInRequest
import com.dwar.app.core.network.resultOf
import javax.inject.Inject

/** Gate & visitors. Guard calls take the community the guard is working; resident calls act on the resident's own flats. */
interface GateRepository {
    // guard
    suspend fun guardCommunities(): Result<List<GateCommunity>>
    suspend fun units(community: GateCommunity, search: String, page: Int): Result<PagedResult<GateUnit>>
    suspend fun active(community: GateCommunity): Result<List<GateVisit>>
    suspend fun walkIn(request: WalkInRequest): Result<GateVisit>
    suspend fun checkIn(community: GateCommunity, visitId: String, confirmedByPhone: Boolean): Result<GateVisit>
    suspend fun checkOut(community: GateCommunity, visitId: String): Result<GateVisit>
    suspend fun collect(community: GateCommunity, visitId: String, code: String): Result<GateVisit>
    suspend fun verifyCode(community: GateCommunity, code: String): Result<CodeMatch>
    suspend fun passCheckIn(community: GateCommunity, passId: String, guestCount: Int): Result<GateVisit>
    suspend fun toggleHelp(community: GateCommunity, helpId: String): Result<HelpToggle>
    suspend fun helpersInside(community: GateCommunity): Result<List<DailyHelp>>
    suspend fun findVehicle(community: GateCommunity, number: String): Result<List<Vehicle>>
    suspend fun openAlerts(community: GateCommunity): Result<List<GateAlert>>
    suspend fun acknowledgeAlert(community: GateCommunity, alertId: String): Result<GateAlert>
    suspend fun resolveAlert(community: GateCommunity, alertId: String): Result<GateAlert>

    // resident
    suspend fun myUnits(): Result<List<GateUnit>>
    suspend fun myVisits(pendingOnly: Boolean, page: Int): Result<PagedResult<GateVisit>>
    suspend fun approve(visitId: String): Result<GateVisit>
    suspend fun deny(visitId: String, reason: String?): Result<GateVisit>
    suspend fun myPasses(page: Int): Result<PagedResult<GatePass>>
    suspend fun createPass(request: PassRequest): Result<GatePass>
    suspend fun cancelPass(passId: String): Result<GatePass>
    suspend fun myHelpers(): Result<List<DailyHelp>>
    suspend fun addHelper(request: MyDailyHelpRequest): Result<DailyHelp>
    suspend fun removeHelper(helpId: String, unitId: String): Result<Unit>
    suspend fun helperAttendance(helpId: String): Result<List<Attendance>>
    suspend fun myVehicles(): Result<List<Vehicle>>
    suspend fun addVehicle(request: VehicleRequest): Result<Vehicle>
    suspend fun removeVehicle(vehicleId: String): Result<Unit>
    suspend fun myAlerts(): Result<List<GateAlert>>
    suspend fun raiseAlert(request: AlertRequest): Result<GateAlert>
    suspend fun notifications(page: Int): Result<PagedResult<AppNotification>>
    suspend fun unreadCount(): Result<Int>
    suspend fun markRead(notificationId: String): Result<Unit>
    suspend fun markAllRead(): Result<Unit>

    companion object {
        const val PAGE_SIZE = 20
    }
}

class GateRepositoryImpl @Inject constructor(
    private val api: DwarApi,
    private val executor: ApiCallExecutor,
) : GateRepository {
    private suspend fun <T> call(block: suspend () -> com.dwar.app.core.network.ApiResponse<T>): Result<T> = resultOf { executor.execute(block) }

    private fun GateCommunity.scope() = ScopeRequest(organizationId, communityId)

    override suspend fun guardCommunities() = call { api.gateCommunities() }

    override suspend fun units(community: GateCommunity, search: String, page: Int) =
        call { api.gateUnits(community.organizationId, community.communityId, search.trim().ifEmpty { null }, page, GateRepository.PAGE_SIZE) }

    override suspend fun active(community: GateCommunity) = call { api.gateActive(community.organizationId, community.communityId) }

    override suspend fun walkIn(request: WalkInRequest) = call { api.gateWalkIn(request) }

    override suspend fun checkIn(community: GateCommunity, visitId: String, confirmedByPhone: Boolean) =
        call { api.gateCheckIn(visitId, CheckInRequest(community.organizationId, community.communityId, confirmedByPhone)) }

    override suspend fun checkOut(community: GateCommunity, visitId: String) = call { api.gateCheckOut(visitId, community.scope()) }

    override suspend fun collect(community: GateCommunity, visitId: String, code: String) =
        call { api.gateCollect(visitId, CodeRequest(community.organizationId, community.communityId, code)) }

    override suspend fun verifyCode(community: GateCommunity, code: String) =
        call { api.gateVerifyCode(CodeRequest(community.organizationId, community.communityId, code)) }

    override suspend fun passCheckIn(community: GateCommunity, passId: String, guestCount: Int) =
        call { api.gatePassCheckIn(passId, PassCheckInRequest(community.organizationId, community.communityId, guestCount)) }

    override suspend fun toggleHelp(community: GateCommunity, helpId: String) = call { api.gateToggleHelp(helpId, community.scope()) }

    override suspend fun helpersInside(community: GateCommunity) = call { api.gateHelpersInside(community.organizationId, community.communityId) }

    override suspend fun findVehicle(community: GateCommunity, number: String) =
        call { api.gateVehicles(community.organizationId, community.communityId, number) }.map { it.items }

    override suspend fun openAlerts(community: GateCommunity) = call { api.gateAlerts(community.organizationId, community.communityId) }.map { it.items }

    override suspend fun acknowledgeAlert(community: GateCommunity, alertId: String) = call { api.gateAcknowledgeAlert(alertId, community.scope()) }

    override suspend fun resolveAlert(community: GateCommunity, alertId: String) = call { api.gateResolveAlert(alertId, community.scope()) }

    override suspend fun myUnits() = call { api.myGateUnits() }

    override suspend fun myVisits(pendingOnly: Boolean, page: Int) = call { api.myVisits(pendingOnly, page, GateRepository.PAGE_SIZE) }

    override suspend fun approve(visitId: String) = call { api.approveVisit(visitId) }

    override suspend fun deny(visitId: String, reason: String?) = call { api.denyVisit(visitId, DecisionRequest(reason?.trim()?.ifEmpty { null })) }

    override suspend fun myPasses(page: Int) = call { api.myPasses(page, GateRepository.PAGE_SIZE) }

    override suspend fun createPass(request: PassRequest) = call { api.createPass(request) }

    override suspend fun cancelPass(passId: String) = call { api.cancelPass(passId) }

    override suspend fun myHelpers() = call { api.myHelpers() }

    override suspend fun addHelper(request: MyDailyHelpRequest) = call { api.addHelper(request) }

    override suspend fun removeHelper(helpId: String, unitId: String) = call { api.removeHelper(helpId, unitId) }.map { }

    override suspend fun helperAttendance(helpId: String) = call { api.helperAttendance(helpId, 1, 50) }.map { it.items }

    override suspend fun myVehicles() = call { api.myVehicles() }

    override suspend fun addVehicle(request: VehicleRequest) = call { api.addVehicle(request) }

    override suspend fun removeVehicle(vehicleId: String) = call { api.removeVehicle(vehicleId) }.map { }

    override suspend fun myAlerts() = call { api.myAlerts() }

    override suspend fun raiseAlert(request: AlertRequest) = call { api.raiseAlert(request) }

    // The server returns the texts in the app's current language.
    override suspend fun notifications(page: Int) = call { api.notifications(page, GateRepository.PAGE_SIZE, AppText.language.code) }

    override suspend fun unreadCount() = call { api.unreadCount() }.map { it.count }

    override suspend fun markRead(notificationId: String) = call { api.markNotificationRead(notificationId) }.map { }

    override suspend fun markAllRead() = call { api.markAllNotificationsRead() }.map { }
}
