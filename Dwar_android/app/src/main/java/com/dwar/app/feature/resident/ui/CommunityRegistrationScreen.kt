package com.dwar.app.feature.resident.ui

import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.PressInteraction
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.ArrowDropDown
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.core.i18n.tr
import com.dwar.app.feature.dropdown.ui.SearchableDropdown
import com.dwar.app.feature.dropdown.ui.SearchablePickerDialog
import com.dwar.app.feature.resident.viewmodel.CommunityRegistrationViewModel
import com.dwar.app.feature.resident.viewmodel.RegistrationField

/** Dropdown key for the RESIDENT_TYPE lookup, served by the MasterData generic dropdown API. */
private const val RESIDENT_TYPE_DROPDOWN_KEY = "resident-type"

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun CommunityRegistrationScreen(
    onBack: () -> Unit,
    onSubmitted: () -> Unit,
    viewModel: CommunityRegistrationViewModel = hiltViewModel(),
) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val communities by viewModel.communities.collectAsStateWithLifecycle()
    var pickingCommunity by rememberSaveable { mutableStateOf(false) }

    LaunchedEffect(state.submitted) { if (state.submitted) onSubmitted() }

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(tr("Register with a community")) },
                navigationIcon = { IconButton(onClick = onBack) { Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = tr("Back")) } },
            )
        },
    ) { padding ->
        Column(
            Modifier.fillMaxSize().padding(padding).imePadding().verticalScroll(rememberScrollState()).padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp),
        ) {
            Text(
                tr("Your community administrator reviews every registration. You'll see the status on your home screen."),
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
            )
            state.submitError?.let {
                Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.errorContainer)) {
                    Text(tr(it), color = MaterialTheme.colorScheme.onErrorContainer, modifier = Modifier.padding(12.dp))
                }
            }

            PickerField(
                label = tr("Community"),
                value = state.community?.let { "${it.communityName} · ${it.organizationName}" }.orEmpty(),
                errorText = state.fieldErrors[RegistrationField.Community],
                enabled = !state.isSubmitting,
                onOpen = { pickingCommunity = true },
            )
            FormField(tr("First name"), state.firstName, viewModel::onFirstNameChange, state.fieldErrors[RegistrationField.FirstName], !state.isSubmitting, capitalizeWords = true)
            FormField(tr("Last name"), state.lastName, viewModel::onLastNameChange, state.fieldErrors[RegistrationField.LastName], !state.isSubmitting, capitalizeWords = true)
            FormField(tr("Email (optional)"), state.email, viewModel::onEmailChange, state.fieldErrors[RegistrationField.Email], !state.isSubmitting, keyboardType = KeyboardType.Email)
            FormField(
                tr("Phone (optional)"), state.phone, viewModel::onPhoneChange, state.fieldErrors[RegistrationField.Phone], !state.isSubmitting,
                keyboardType = KeyboardType.Phone, placeholder = "+919876543210",
            )
            SearchableDropdown(
                dropdownKey = RESIDENT_TYPE_DROPDOWN_KEY,
                selectedValue = state.residentTypeId,
                onValueSelected = viewModel::onResidentTypeSelected,
                label = tr("Resident type"),
                errorText = state.fieldErrors[RegistrationField.ResidentType],
                enabled = !state.isSubmitting,
            )

            Button(
                onClick = viewModel::submit,
                enabled = !state.isSubmitting,
                modifier = Modifier.fillMaxWidth().padding(top = 8.dp).height(48.dp),
            ) {
                if (state.isSubmitting) CircularProgressIndicator(Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                else Text(tr("Submit registration"))
            }
        }
    }

    if (pickingCommunity) {
        SearchablePickerDialog(
            title = tr("Choose your community"),
            state = communities,
            itemKey = { it.communityId },
            itemLabel = { it.communityName },
            itemSupportingText = { it.organizationName },
            selectedKey = state.community?.communityId,
            onQueryChange = viewModel::onCommunitySearchChange,
            onLoadMore = viewModel::loadMoreCommunities,
            onRetry = viewModel::retryCommunities,
            onSelect = {
                viewModel.onCommunitySelected(it)
                pickingCommunity = false
            },
            onDismiss = { pickingCommunity = false },
        )
    }
}

@Composable
private fun FormField(
    label: String,
    value: String,
    onValueChange: (String) -> Unit,
    errorText: String?,
    enabled: Boolean,
    keyboardType: KeyboardType = KeyboardType.Text,
    capitalizeWords: Boolean = false,
    placeholder: String? = null,
) {
    OutlinedTextField(
        value = value,
        onValueChange = onValueChange,
        label = { Text(label) },
        placeholder = placeholder?.let { { Text(it) } },
        isError = errorText != null,
        supportingText = errorText?.let { { Text(tr(it)) } },
        keyboardOptions = KeyboardOptions(
            keyboardType = keyboardType,
            capitalization = if (capitalizeWords) KeyboardCapitalization.Words else KeyboardCapitalization.None,
            imeAction = ImeAction.Next,
        ),
        singleLine = true,
        enabled = enabled,
        modifier = Modifier.fillMaxWidth(),
    )
}

@Composable
private fun PickerField(label: String, value: String, errorText: String?, enabled: Boolean, onOpen: () -> Unit) {
    val interactions = remember { MutableInteractionSource() }
    LaunchedEffect(interactions, enabled) {
        interactions.interactions.collect { if (enabled && it is PressInteraction.Release) onOpen() }
    }
    OutlinedTextField(
        value = value,
        onValueChange = {},
        readOnly = true,
        enabled = enabled,
        label = { Text(label) },
        placeholder = { Text(tr("Select")) },
        trailingIcon = { Icon(Icons.Filled.ArrowDropDown, contentDescription = null) },
        isError = errorText != null,
        supportingText = errorText?.let { { Text(tr(it)) } },
        interactionSource = interactions,
        singleLine = true,
        modifier = Modifier.fillMaxWidth(),
    )
}
