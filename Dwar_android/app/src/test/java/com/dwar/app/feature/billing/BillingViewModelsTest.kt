package com.dwar.app.feature.billing

import androidx.lifecycle.SavedStateHandle
import com.dwar.app.MainDispatcherRule
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.Bill
import com.dwar.app.core.network.BillDetail
import com.dwar.app.core.network.BillLine
import com.dwar.app.core.network.MyBilling
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test

private val december = Bill(
    "b1", "MB-202612-0001", "u1", "Tower A · A-101", "2026-12-01", "2026-12-02", "2026-12-17",
    1200.0, 3.5, 4200.0, 2000.0, 2200.0, "PARTIALLY_PAID", false, false, null, "/api/resident/files/x/content",
)

private class FakeBillingRepository(var overview: Result<MyBilling>) : BillingRepository {
    val opened = mutableListOf<String>()
    override suspend fun overview() = overview
    override suspend fun bill(id: String) =
        Result.success(BillDetail(december, listOf(BillLine("MAINTENANCE", "Maintenance", 4200.0)), emptyList(), null, "UPI: x@y")).also { opened += id }
}

class BillingViewModelsTest {
    @get:Rule val main = MainDispatcherRule()

    @Test
    fun maintenance_showsDuesAndBills() = runTest {
        val vm = MaintenanceViewModel(FakeBillingRepository(Result.success(MyBilling(2200.0, 0.0, listOf(december), "UPI: x@y")))); advanceUntilIdle()
        assertEquals(2200.0, vm.state.value.data!!.totalDue, 0.001)
        assertEquals("MB-202612-0001", vm.state.value.data!!.bills.single().number)
        assertNull(vm.state.value.error)
    }

    @Test
    fun maintenance_showsAFriendlyErrorAndRecovers() = runTest {
        val repo = FakeBillingRepository(Result.failure(ApiFailure.Network()))
        val vm = MaintenanceViewModel(repo); advanceUntilIdle()
        assertEquals("Can't reach Dwar. Check your connection and try again.", vm.state.value.error)
        repo.overview = Result.success(MyBilling(0.0, 0.0, emptyList(), null))
        vm.load(); advanceUntilIdle()
        assertNull(vm.state.value.error)
        assertTrue(vm.state.value.data!!.bills.isEmpty())
    }

    @Test
    fun bill_loadsTheBillFromTheRoute() = runTest {
        val repo = FakeBillingRepository(Result.success(MyBilling(0.0, 0.0, emptyList(), null)))
        val vm = BillViewModel(SavedStateHandle(mapOf("id" to "b1")), repo); advanceUntilIdle()
        assertEquals(listOf("b1"), repo.opened)
        assertEquals(2200.0, vm.state.value.detail!!.bill.balance, 0.001)
    }

    @Test
    fun format_usesIndianGrouping() {
        assertEquals("₹1,23,456.50", BillingFormat.money(123456.5))
        assertEquals("₹999.00", BillingFormat.money(999.0))
        assertEquals("₹12,34,567.00", BillingFormat.money(1234567.0))
        assertEquals("Partly paid", BillingFormat.status("PARTIALLY_PAID"))
        assertEquals("17 Dec 2026", BillingFormat.date("2026-12-17", "en"))
    }
}
