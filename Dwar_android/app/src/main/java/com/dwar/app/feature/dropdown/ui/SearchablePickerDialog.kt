package com.dwar.app.feature.dropdown.ui

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Check
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.derivedStateOf
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.compose.ui.window.Dialog
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.paging.PagedSearchState

/**
 * Search box + paged result list in a dialog. Shared by [SearchableDropdown] and any other
 * server-searched picker so every list in the app behaves the same way.
 */
@Composable
fun <T> SearchablePickerDialog(
    title: String,
    state: PagedSearchState<T>,
    itemKey: (T) -> String,
    itemLabel: (T) -> String,
    itemSupportingText: (T) -> String? = { null },
    selectedKey: String?,
    onQueryChange: (String) -> Unit,
    onLoadMore: () -> Unit,
    onRetry: () -> Unit,
    onSelect: (T) -> Unit,
    onDismiss: () -> Unit,
    onClear: (() -> Unit)? = null,
) {
    val listState = rememberLazyListState()
    val nearEnd by remember {
        derivedStateOf {
            val last = listState.layoutInfo.visibleItemsInfo.lastOrNull()?.index ?: 0
            last >= listState.layoutInfo.totalItemsCount - LOAD_MORE_THRESHOLD
        }
    }
    LaunchedEffect(nearEnd, state.items.size) { if (nearEnd && state.hasMore) onLoadMore() }

    Dialog(onDismissRequest = onDismiss) {
        Surface(shape = MaterialTheme.shapes.large, tonalElevation = 6.dp) {
            Column(Modifier.padding(vertical = 16.dp)) {
                Text(title, style = MaterialTheme.typography.titleLarge, modifier = Modifier.padding(horizontal = 20.dp))
                OutlinedTextField(
                    value = state.query,
                    onValueChange = onQueryChange,
                    placeholder = { Text(tr("Search")) },
                    leadingIcon = { Icon(Icons.Filled.Search, contentDescription = null) },
                    singleLine = true,
                    modifier = Modifier.fillMaxWidth().padding(horizontal = 16.dp, vertical = 12.dp),
                )
                HorizontalDivider()
                Box(Modifier.fillMaxWidth().heightIn(min = 120.dp, max = 400.dp)) {
                    when {
                        state.error != null && state.items.isEmpty() -> PickerMessage(tr(state.error), actionLabel = tr("Retry"), onAction = onRetry)
                        state.isEmptyResult -> PickerMessage(if (state.query.isBlank()) tr("Nothing to choose from yet.") else tr("No matches for \"{{query}}\".", "query" to state.query))
                        state.items.isEmpty() && state.isLoading -> CircularProgressIndicator(Modifier.align(Alignment.Center))
                        else -> LazyColumn(state = listState) {
                            items(state.items, key = itemKey) { item ->
                                PickerRow(
                                    label = itemLabel(item),
                                    supporting = itemSupportingText(item),
                                    selected = itemKey(item) == selectedKey,
                                    onClick = { onSelect(item) },
                                )
                            }
                            if (state.isLoading || state.error != null) {
                                item(key = "footer") {
                                    Box(Modifier.fillMaxWidth().padding(12.dp), contentAlignment = Alignment.Center) {
                                        if (state.error != null) TextButton(onClick = onRetry) { Text(tr("Couldn't load more. Retry")) }
                                        else CircularProgressIndicator(Modifier.size(24.dp), strokeWidth = 2.dp)
                                    }
                                }
                            }
                        }
                    }
                }
                HorizontalDivider()
                Row(Modifier.fillMaxWidth().padding(horizontal = 8.dp), horizontalArrangement = Arrangement.End) {
                    if (onClear != null && selectedKey != null) TextButton(onClick = onClear) { Text(tr("Clear")) }
                    TextButton(onClick = onDismiss) { Text(tr("Cancel")) }
                }
            }
        }
    }
}

@Composable
private fun PickerRow(label: String, supporting: String?, selected: Boolean, onClick: () -> Unit) {
    Row(
        Modifier.fillMaxWidth().clickable(onClick = onClick).padding(horizontal = 20.dp, vertical = 12.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Column(Modifier.weight(1f)) {
            Text(label, style = MaterialTheme.typography.bodyLarge)
            if (supporting != null) Text(supporting, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
        }
        if (selected) Icon(Icons.Filled.Check, contentDescription = tr("Selected"), tint = MaterialTheme.colorScheme.primary)
    }
}

@Composable
private fun PickerMessage(message: String, actionLabel: String? = null, onAction: () -> Unit = {}) {
    Column(Modifier.fillMaxWidth().padding(24.dp), horizontalAlignment = Alignment.CenterHorizontally) {
        Text(message, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
        if (actionLabel != null) TextButton(onClick = onAction) { Text(actionLabel) }
    }
}

private const val LOAD_MORE_THRESHOLD = 3
