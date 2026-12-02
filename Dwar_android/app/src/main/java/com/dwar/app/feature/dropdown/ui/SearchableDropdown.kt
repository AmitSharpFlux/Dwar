package com.dwar.app.feature.dropdown.ui

import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.PressInteraction
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.ArrowDropDown
import androidx.compose.material3.Icon
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.core.i18n.tr
import com.dwar.app.feature.dropdown.viewmodel.DropdownViewModel

/**
 * The one reusable dropdown for every database-driven list, backed by
 * GET /api/masterdata/dropdowns/{dropdownKey}. Never pass hardcoded options to a screen.
 */
@Composable
fun SearchableDropdown(
    dropdownKey: String,
    selectedValue: String?,
    onValueSelected: (String?) -> Unit,
    label: String,
    modifier: Modifier = Modifier,
    placeholder: String? = null,
    errorText: String? = null,
    enabled: Boolean = true,
) {
    val viewModel: DropdownViewModel = hiltViewModel(key = "dropdown:$dropdownKey")
    LaunchedEffect(dropdownKey) { viewModel.bind(dropdownKey) }
    val state by viewModel.state.collectAsStateWithLifecycle()
    val selectedItem by viewModel.selectedItem.collectAsStateWithLifecycle()
    var open by rememberSaveable { mutableStateOf(false) }

    val shownLabel = selectedItem?.takeIf { it.value == selectedValue }?.label ?: viewModel.labelFor(selectedValue).orEmpty()
    val interactions = remember { MutableInteractionSource() }
    LaunchedEffect(interactions, enabled) {
        interactions.interactions.collect { if (enabled && it is PressInteraction.Release) open = true }
    }

    OutlinedTextField(
        value = shownLabel,
        onValueChange = {},
        readOnly = true,
        enabled = enabled,
        label = { Text(label) },
        placeholder = { Text(placeholder ?: tr("Select")) },
        trailingIcon = { Icon(Icons.Filled.ArrowDropDown, contentDescription = null) },
        isError = errorText != null,
        supportingText = errorText?.let { { Text(tr(it)) } },
        interactionSource = interactions,
        singleLine = true,
        modifier = modifier.fillMaxWidth(),
    )

    if (open) {
        SearchablePickerDialog(
            title = label,
            state = state,
            itemKey = { it.value },
            itemLabel = { it.label },
            selectedKey = selectedValue,
            onQueryChange = viewModel::onQueryChange,
            onLoadMore = viewModel::loadMore,
            onRetry = viewModel::retry,
            onSelect = { item ->
                viewModel.select(item)
                onValueSelected(item.value)
                open = false
            },
            onClear = {
                viewModel.select(null)
                onValueSelected(null)
                open = false
            },
            onDismiss = { open = false },
        )
    }
}
