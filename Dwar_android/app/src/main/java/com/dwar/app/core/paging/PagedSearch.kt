package com.dwar.app.core.paging

import com.dwar.app.core.network.PagedResult
import com.dwar.app.core.network.userMessage
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.FlowPreview
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.debounce
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch

data class PagedSearchState<T>(
    val query: String = "",
    val items: List<T> = emptyList(),
    val totalCount: Int = 0,
    val page: Int = 0,
    val isLoading: Boolean = false,
    val error: String? = null,
) {
    val hasMore: Boolean get() = items.size < totalCount
    val isEmptyResult: Boolean get() = !isLoading && error == null && page > 0 && items.isEmpty()
}

/**
 * Debounced, server-side search with "load more" paging over any search+page+pageSize endpoint.
 * Typing restarts from page 1 and cancels the previous search; results for an outdated query are dropped.
 */
@OptIn(FlowPreview::class)
class PagedSearch<T>(
    private val scope: CoroutineScope,
    private val debounceMillis: Long = DEFAULT_DEBOUNCE_MILLIS,
    private val fetch: suspend (search: String, page: Int) -> Result<PagedResult<T>>,
) {
    private val query = MutableStateFlow("")
    private val mutableState = MutableStateFlow(PagedSearchState<T>())
    val state: StateFlow<PagedSearchState<T>> = mutableState.asStateFlow()
    private var started = false

    fun start() {
        if (started) return
        started = true
        scope.launch { query.debounce(debounceMillis).collectLatest { load(it, page = 1) } }
    }

    fun onQueryChange(text: String) {
        val limited = text.take(MAX_QUERY_LENGTH)
        mutableState.update { it.copy(query = limited) }
        query.value = limited
    }

    fun loadMore() {
        val current = mutableState.value
        if (current.isLoading || !current.hasMore || current.error != null) return
        scope.launch { load(query.value, current.page + 1) }
    }

    fun retry() {
        val current = mutableState.value
        if (current.isLoading) return
        scope.launch { load(query.value, if (current.items.isEmpty()) 1 else current.page + 1) }
    }

    private suspend fun load(search: String, page: Int) {
        mutableState.update { it.copy(isLoading = true, error = null) }
        val result = fetch(search, page)
        if (search != query.value) return
        result
            .onSuccess { paged ->
                mutableState.update {
                    it.copy(
                        items = if (page == 1) paged.items else it.items + paged.items,
                        totalCount = paged.totalCount,
                        page = page,
                        isLoading = false,
                    )
                }
            }
            .onFailure { failure -> mutableState.update { it.copy(isLoading = false, error = failure.userMessage) } }
    }

    companion object {
        const val DEFAULT_DEBOUNCE_MILLIS = 300L
        /** Matches the backend [StringLength(200)] on the search parameter. */
        const val MAX_QUERY_LENGTH = 200
    }
}
