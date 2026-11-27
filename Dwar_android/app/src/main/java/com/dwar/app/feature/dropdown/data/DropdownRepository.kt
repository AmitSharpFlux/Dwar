package com.dwar.app.feature.dropdown.data

import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.DropdownItem
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.resultOf
import javax.inject.Inject

/** Same contract as the web SearchableDropdown: GET /api/masterdata/dropdowns/{key}?search&page&pageSize. */
interface DropdownRepository {
    suspend fun getItems(key: String, search: String?, page: Int, pageSize: Int = PAGE_SIZE): Result<PagedResult<DropdownItem>>

    companion object {
        const val PAGE_SIZE = 20
    }
}

class DropdownRepositoryImpl @Inject constructor(
    private val api: DwarApi,
    private val executor: ApiCallExecutor,
) : DropdownRepository {
    override suspend fun getItems(key: String, search: String?, page: Int, pageSize: Int) = resultOf {
        executor.execute { api.dropdown(key, search?.trim()?.takeIf { it.isNotEmpty() }, page, pageSize) }
    }
}
