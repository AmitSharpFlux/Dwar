package com.dwar.app.feature.dropdown

import com.dwar.app.MainDispatcherRule
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.DropdownItem
import com.dwar.app.core.network.PagedResult
import com.dwar.app.feature.dropdown.data.DropdownRepository
import com.dwar.app.feature.dropdown.viewmodel.DropdownViewModel
import kotlinx.coroutines.test.advanceTimeBy
import kotlinx.coroutines.test.advanceUntilIdle
import kotlinx.coroutines.test.runCurrent
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test

/** Serves a fixed list of 45 items with server-style search and paging, recording each call. */
private class FakeDropdownRepository(total: Int = 45) : DropdownRepository {
    val all = (1..total).map { DropdownItem("v$it", "Item $it") }
    val calls = mutableListOf<Triple<String, String?, Int>>()
    var failNext = false

    override suspend fun getItems(key: String, search: String?, page: Int, pageSize: Int): Result<PagedResult<DropdownItem>> {
        calls += Triple(key, search, page)
        if (failNext) {
            failNext = false
            return Result.failure(ApiFailure.Network())
        }
        val filtered = all.filter { search.isNullOrBlank() || it.label.contains(search, ignoreCase = true) }
        return Result.success(PagedResult(filtered.drop((page - 1) * pageSize).take(pageSize), filtered.size, page, pageSize))
    }
}

class DropdownViewModelTest {
    @get:Rule val main = MainDispatcherRule()

    @Test fun `loads first page for the bound key after the debounce`() = runTest(main.dispatcher) {
        val repository = FakeDropdownRepository()
        val viewModel = DropdownViewModel(repository).apply { bind("resident-type") }
        advanceUntilIdle()
        assertEquals(listOf(Triple("resident-type", "", 1)), repository.calls)
        assertEquals(20, viewModel.state.value.items.size)
        assertTrue(viewModel.state.value.hasMore)
    }

    @Test fun `rapid typing sends one debounced search`() = runTest(main.dispatcher) {
        val repository = FakeDropdownRepository()
        val viewModel = DropdownViewModel(repository).apply { bind("resident-type") }
        advanceUntilIdle()
        repository.calls.clear()
        viewModel.onQueryChange("I")
        advanceTimeBy(100)
        viewModel.onQueryChange("Item")
        advanceTimeBy(100)
        viewModel.onQueryChange("Item 4")
        advanceTimeBy(299)
        runCurrent()
        assertTrue(repository.calls.isEmpty())
        advanceUntilIdle()
        assertEquals(listOf(Triple("resident-type", "Item 4", 1)), repository.calls)
        // "Item 4" and "Item 40".."Item 45"
        assertEquals(7, viewModel.state.value.totalCount)
    }

    @Test fun `load more appends pages until everything is loaded`() = runTest(main.dispatcher) {
        val repository = FakeDropdownRepository()
        val viewModel = DropdownViewModel(repository).apply { bind("resident-type") }
        advanceUntilIdle()
        viewModel.loadMore(); advanceUntilIdle()
        viewModel.loadMore(); advanceUntilIdle()
        assertEquals(45, viewModel.state.value.items.size)
        assertFalse(viewModel.state.value.hasMore)
        viewModel.loadMore(); advanceUntilIdle()
        assertEquals(listOf(1, 2, 3), repository.calls.map { it.third })
    }

    @Test fun `new search restarts from page one`() = runTest(main.dispatcher) {
        val repository = FakeDropdownRepository()
        val viewModel = DropdownViewModel(repository).apply { bind("resident-type") }
        advanceUntilIdle()
        viewModel.loadMore(); advanceUntilIdle()
        viewModel.onQueryChange("Item 1"); advanceUntilIdle()
        val state = viewModel.state.value
        assertEquals(1, state.page)
        assertTrue(state.items.all { it.label.contains("Item 1") })
    }

    @Test fun `error then retry recovers`() = runTest(main.dispatcher) {
        val repository = FakeDropdownRepository().apply { failNext = true }
        val viewModel = DropdownViewModel(repository).apply { bind("resident-type") }
        advanceUntilIdle()
        assertEquals(ApiFailure.Network().message, viewModel.state.value.error)
        viewModel.retry(); advanceUntilIdle()
        assertNull(viewModel.state.value.error)
        assertEquals(20, viewModel.state.value.items.size)
    }

    @Test fun `empty result is reported`() = runTest(main.dispatcher) {
        val viewModel = DropdownViewModel(FakeDropdownRepository()).apply { bind("resident-type") }
        viewModel.onQueryChange("zzz"); advanceUntilIdle()
        assertTrue(viewModel.state.value.isEmptyResult)
    }

    @Test fun `remembers the selected label`() = runTest(main.dispatcher) {
        val viewModel = DropdownViewModel(FakeDropdownRepository()).apply { bind("resident-type") }
        advanceUntilIdle()
        viewModel.select(DropdownItem("v99", "Tenant"))
        assertEquals("Tenant", viewModel.labelFor("v99"))
        assertEquals("Item 2", viewModel.labelFor("v2"))
        assertNull(viewModel.labelFor(null))
    }
}
