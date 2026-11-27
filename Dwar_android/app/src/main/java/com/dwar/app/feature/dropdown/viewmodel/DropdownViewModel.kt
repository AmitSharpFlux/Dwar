package com.dwar.app.feature.dropdown.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.DropdownItem
import com.dwar.app.core.paging.PagedSearch
import com.dwar.app.core.paging.PagedSearchState
import com.dwar.app.feature.dropdown.data.DropdownRepository
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import javax.inject.Inject

/** Backs one SearchableDropdown instance. Call [bind] once with the dropdown key. */
@HiltViewModel
class DropdownViewModel @Inject constructor(
    private val repository: DropdownRepository,
) : ViewModel() {
    private var key: String? = null
    private val search = PagedSearch(viewModelScope) { text, page ->
        repository.getItems(requireNotNull(key), text, page)
    }
    val state: StateFlow<PagedSearchState<DropdownItem>> = search.state

    private val selected = MutableStateFlow<DropdownItem?>(null)
    val selectedItem: StateFlow<DropdownItem?> = selected.asStateFlow()

    fun bind(dropdownKey: String) {
        if (key != null) return
        key = dropdownKey
        search.start()
    }

    fun onQueryChange(text: String) = search.onQueryChange(text)
    fun loadMore() = search.loadMore()
    fun retry() = search.retry()

    fun select(item: DropdownItem?) {
        selected.value = item
    }

    /** Label to show for [value]: the remembered selection, else a loaded item, else null. */
    fun labelFor(value: String?): String? {
        if (value == null) return null
        selected.value?.takeIf { it.value == value }?.let { return it.label }
        return state.value.items.firstOrNull { it.value == value }?.label
    }
}
