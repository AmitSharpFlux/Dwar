package com.dwar.app.feature.gate.ui

import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.PressInteraction
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.ArrowDropDown
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Remove
import androidx.compose.material.icons.filled.Warning
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.ExtendedFloatingActionButton
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Switch
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.feature.files.PhotoPicker
import com.dwar.app.feature.files.RemotePhoto
import com.dwar.app.core.designsystem.DwarColors
import com.dwar.app.core.i18n.LanguageIconButton
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.CodeMatch
import com.dwar.app.core.network.GateAlert
import com.dwar.app.core.network.GateCommunity
import com.dwar.app.core.network.GateVisit
import com.dwar.app.feature.dropdown.ui.SearchablePickerDialog
import com.dwar.app.feature.gate.viewmodel.GuardViewModel
import com.dwar.app.feature.gate.viewmodel.WalkInField
import com.dwar.app.feature.gate.viewmodel.WalkInViewModel

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun GuardHomeScreen(viewModel: GuardViewModel, onNewVisitor: (GateCommunity) -> Unit, onLogout: () -> Unit) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    var confirmLogout by rememberSaveable { mutableStateOf(false) }
    var phoneConfirm by remember { mutableStateOf<GateVisit?>(null) }
    NoticeEffect(state.notice, snackbar, viewModel::onNoticeShown)
    PollWhileResumed { viewModel.refresh() }

    Scaffold(
        topBar = {
            TopAppBar(
                title = {
                    Column {
                        Text(tr("Gate desk"))
                        state.community?.let { Text(it.communityName, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant) }
                    }
                },
                actions = {
                    LanguageIconButton()
                    IconButton(onClick = { viewModel.refresh(reportErrors = true) }) { Icon(Icons.Filled.Refresh, contentDescription = tr("Refresh")) }
                    IconButton(onClick = { confirmLogout = true }) { Icon(Icons.AutoMirrored.Filled.Logout, contentDescription = tr("Sign out")) }
                },
            )
        },
        floatingActionButton = {
            state.community?.let { community ->
                ExtendedFloatingActionButton(
                    onClick = { onNewVisitor(community) },
                    icon = { Icon(Icons.Filled.Add, contentDescription = null) },
                    text = { Text(tr("New visitor")) },
                )
            }
        },
        snackbarHost = { SnackbarHost(snackbar) },
    ) { padding ->
        Box(Modifier.fillMaxSize().padding(padding)) {
            when {
                state.isLoading -> CircularProgressIndicator(Modifier.align(Alignment.Center))
                state.loadError != null -> Column(
                    Modifier.fillMaxSize().padding(32.dp),
                    horizontalAlignment = Alignment.CenterHorizontally,
                    verticalArrangement = Arrangement.Center,
                ) {
                    Text(tr(state.loadError!!), textAlign = TextAlign.Center)
                    Spacer(Modifier.height(16.dp))
                    Button(onClick = viewModel::loadCommunities) { Text(tr("Try again")) }
                }
                else -> LazyColumn(
                    contentPadding = PaddingValues(start = 16.dp, end = 16.dp, top = 8.dp, bottom = 96.dp),
                    verticalArrangement = Arrangement.spacedBy(12.dp),
                ) {
                    if (state.communities.size > 1) {
                        item(key = "communities") {
                            ChoiceChips(state.communities, state.community, { it.communityName }, viewModel::selectCommunity)
                        }
                    }
                    items(state.alerts, key = { "alert-" + it.id }) { alert ->
                        AlertCard(alert, busy = alert.id in state.busy, onAcknowledge = { viewModel.acknowledge(alert.id) }, onResolve = { viewModel.resolve(alert.id) })
                    }
                    item(key = "code") {
                        CodeCard(
                            code = state.code,
                            match = state.codeMatch,
                            verifying = state.isVerifying,
                            busy = state.busy.isNotEmpty(),
                            onCodeChange = viewModel::onCodeChange,
                            onVerify = viewModel::verifyCode,
                            onLetIn = viewModel::letInWithPass,
                            onToggleHelp = { viewModel.toggleHelper(it, clearCode = true) },
                            onHandOver = viewModel::handOverParcel,
                        )
                    }
                    item(key = "active-title") { SectionTitle(tr("At the gate now")) }
                    if (state.active.isEmpty()) item(key = "active-empty") { Text(tr("Nobody at the gate right now."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
                    items(state.active, key = { it.id }) { visit ->
                        VisitCard(
                            visit,
                            busy = visit.id in state.busy,
                            onLetIn = { viewModel.checkIn(visit.id, confirmedByPhone = false) },
                            onConfirmByPhone = { phoneConfirm = visit },
                            onCheckOut = { viewModel.checkOut(visit.id) },
                        )
                    }
                    item(key = "help-title") { SectionTitle(tr("Daily help inside")) }
                    if (state.helpersInside.isEmpty()) item(key = "help-empty") { Text(tr("No daily help inside."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
                    items(state.helpersInside, key = { "help-" + it.id }) { help ->
                        Card(Modifier.fillMaxWidth()) {
                            Row(Modifier.padding(16.dp), verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                                RemotePhoto(help.photoUrl, help.name, 44.dp)
                                Column(Modifier.weight(1f)) {
                                    Text(help.name, style = MaterialTheme.typography.titleMedium)
                                    Text(
                                        listOf(typeLabel(help.category), help.units.joinToString { it.label }, tr("since") + " " + formatTime(help.lastCheckIn)).joinToString(" · "),
                                        style = MaterialTheme.typography.bodySmall,
                                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                                    )
                                }
                                OutlinedButton(onClick = { viewModel.toggleHelper(help.id) }, enabled = help.id !in state.busy) { Text(tr("Check out")) }
                            }
                        }
                    }
                    item(key = "vehicle") {
                        VehicleSearchCard(state.vehicleQuery, state.vehicleResults, viewModel::onVehicleQueryChange, viewModel::searchVehicle)
                    }
                }
            }
        }
    }

    phoneConfirm?.let { visit ->
        AlertDialog(
            onDismissRequest = { phoneConfirm = null },
            title = { Text(tr("Resident confirmed by phone?")) },
            text = { Text(tr("Let {{name}} in only if a resident of {{flat}} confirmed on a call. This is recorded.", "name" to visit.visitorName, "flat" to visit.unitLabel)) },
            confirmButton = { TextButton(onClick = { viewModel.checkIn(visit.id, confirmedByPhone = true); phoneConfirm = null }) { Text(tr("Let in")) } },
            dismissButton = { TextButton(onClick = { phoneConfirm = null }) { Text(tr("Cancel")) } },
        )
    }
    if (confirmLogout) {
        AlertDialog(
            onDismissRequest = { confirmLogout = false },
            title = { Text(tr("Sign out?")) },
            text = { Text(tr("You'll need to sign in again to see your home.")) },
            confirmButton = { TextButton(onClick = { confirmLogout = false; onLogout() }) { Text(tr("Sign out")) } },
            dismissButton = { TextButton(onClick = { confirmLogout = false }) { Text(tr("Cancel")) } },
        )
    }
}

@Composable
private fun AlertCard(alert: GateAlert, busy: Boolean, onAcknowledge: () -> Unit, onResolve: () -> Unit) {
    Card(Modifier.fillMaxWidth(), colors = CardDefaults.cardColors(containerColor = DwarColors.RejectedContainer)) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Icon(Icons.Filled.Warning, contentDescription = null, tint = DwarColors.RejectedContent)
                Spacer(Modifier.width(8.dp))
                Text(
                    "${typeLabel(alert.alertType)} · ${alert.unitLabel ?: tr("Unknown flat")}",
                    style = MaterialTheme.typography.titleMedium,
                    color = DwarColors.RejectedContent,
                    modifier = Modifier.weight(1f),
                )
                StatusChip(alert.status)
            }
            alert.message?.let { Text(it) }
            Text(formatTime(alert.raisedAt), style = MaterialTheme.typography.bodySmall)
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                if (alert.status == "OPEN") {
                    Button(onClick = onAcknowledge, enabled = !busy, colors = ButtonDefaults.buttonColors(containerColor = DwarColors.Rose600)) { Text(tr("Acknowledge")) }
                }
                OutlinedButton(onClick = onResolve, enabled = !busy) { Text(tr("Resolve")) }
            }
        }
    }
}

@Composable
private fun CodeCard(
    code: String,
    match: CodeMatch?,
    verifying: Boolean,
    busy: Boolean,
    onCodeChange: (String) -> Unit,
    onVerify: () -> Unit,
    onLetIn: (Int) -> Unit,
    onToggleHelp: (String) -> Unit,
    onHandOver: () -> Unit,
) {
    var guests by remember(match) { mutableIntStateOf(1) }
    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            Text(tr("Enter a code"), style = MaterialTheme.typography.titleMedium)
            Text(tr("Pre-approval codes, daily help passcodes and parcel collection codes."), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedTextField(
                    value = code,
                    onValueChange = onCodeChange,
                    label = { Text(tr("6-digit code")) },
                    singleLine = true,
                    textStyle = MaterialTheme.typography.titleLarge.copy(fontFamily = FontFamily.Monospace, letterSpacing = MaterialTheme.typography.titleLarge.letterSpacing),
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.NumberPassword, imeAction = ImeAction.Done),
                    keyboardActions = KeyboardActions(onDone = { onVerify() }),
                    modifier = Modifier.weight(1f),
                )
                Button(onClick = onVerify, enabled = code.length == 6 && !verifying, modifier = Modifier.height(56.dp)) {
                    if (verifying) CircularProgressIndicator(Modifier.size(18.dp), strokeWidth = 2.dp) else Text(tr("Check code"))
                }
            }
            when (match?.kind) {
                "PASS" -> match.pass?.let { pass ->
                    ResultBox(DwarColors.ApprovedContainer) {
                        Text(tr("Pre-approved visitor"), fontWeight = FontWeight.SemiBold, color = DwarColors.ApprovedContent)
                        Text("${pass.visitorName} · ${visitorDetails(pass.visitorType, pass.company, null, 1)}")
                        Text("${tr("For")} ${pass.unitLabel} · ${tr("Entries used")}: ${pass.usedEntries}/${pass.maxEntries}", style = MaterialTheme.typography.bodySmall)
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            Text(tr("People"), modifier = Modifier.weight(1f))
                            Stepper(guests, onChange = { guests = it.coerceIn(1, 50) })
                        }
                        Button(onClick = { onLetIn(guests) }, enabled = !busy, modifier = Modifier.fillMaxWidth()) { Text(tr("Let in")) }
                    }
                }
                "DAILY_HELP" -> match.dailyHelp?.let { help ->
                    ResultBox(MaterialTheme.colorScheme.primaryContainer) {
                        Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                            // Compare the person at the gate with their photo before letting them in.
                            RemotePhoto(help.photoUrl, help.name, 72.dp)
                            Column {
                                Text(tr("Daily help"), fontWeight = FontWeight.SemiBold)
                                Text("${help.name} · ${typeLabel(help.category)}")
                                Text(help.units.joinToString { it.label }.ifEmpty { tr("No flats linked") }, style = MaterialTheme.typography.bodySmall)
                            }
                        }
                        Button(onClick = { onToggleHelp(help.id) }, enabled = !busy, modifier = Modifier.fillMaxWidth()) {
                            Text(if (help.isInside) tr("Check out") else tr("Check in"))
                        }
                    }
                }
                "PARCEL" -> match.parcel?.let { parcel ->
                    ResultBox(DwarColors.PendingContainer) {
                        Text(tr("Parcel waiting at the gate"), fontWeight = FontWeight.SemiBold, color = DwarColors.PendingContent)
                        Text("${parcel.company ?: parcel.visitorName} · ${tr("For")} ${parcel.unitLabel}")
                        Button(onClick = onHandOver, enabled = !busy, modifier = Modifier.fillMaxWidth()) { Text(tr("Hand over parcel")) }
                    }
                }
            }
        }
    }
}

@Composable
private fun ResultBox(color: androidx.compose.ui.graphics.Color, content: @Composable () -> Unit) {
    Card(Modifier.fillMaxWidth(), colors = CardDefaults.cardColors(containerColor = color)) {
        Column(Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) { content() }
    }
}

@Composable
fun Stepper(value: Int, onChange: (Int) -> Unit) {
    Row(verticalAlignment = Alignment.CenterVertically) {
        IconButton(onClick = { onChange(value - 1) }) { Icon(Icons.Filled.Remove, contentDescription = tr("Fewer")) }
        Text(value.toString(), style = MaterialTheme.typography.titleMedium, modifier = Modifier.width(32.dp), textAlign = TextAlign.Center)
        IconButton(onClick = { onChange(value + 1) }) { Icon(Icons.Filled.Add, contentDescription = tr("More")) }
    }
}

@Composable
private fun VisitCard(visit: GateVisit, busy: Boolean, onLetIn: () -> Unit, onConfirmByPhone: () -> Unit, onCheckOut: () -> Unit) {
    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                RemotePhoto(visit.photoUrl, visit.visitorName, 44.dp)
                Column(Modifier.weight(1f)) {
                    Text(visit.visitorName, style = MaterialTheme.typography.titleMedium)
                    Text(visitorDetails(visit.visitorType, visit.company, visit.vehicleNumber, visit.guestCount), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
                StatusChip(visit.status)
            }
            Text("${visit.unitLabel} · ${formatTime(visit.checkedInAt ?: visit.requestedAt)}", style = MaterialTheme.typography.bodyMedium)
            if (visit.overstaying) Pill(tr("Overstaying"), DwarColors.Rose600, androidx.compose.ui.graphics.Color.White)
            visit.decisionNote?.let { Text(tr(it), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant) }
            when (visit.status) {
                "APPROVED" -> Button(onClick = onLetIn, enabled = !busy, modifier = Modifier.fillMaxWidth()) { Text(tr("Let in")) }
                "PENDING_APPROVAL", "EXPIRED" -> OutlinedButton(onClick = onConfirmByPhone, enabled = !busy, modifier = Modifier.fillMaxWidth()) { Text(tr("Confirmed by phone")) }
                "CHECKED_IN" -> OutlinedButton(onClick = onCheckOut, enabled = !busy, modifier = Modifier.fillMaxWidth()) { Text(tr("Check out")) }
                "AT_GATE" -> Text(tr("Waiting for collection code"), style = MaterialTheme.typography.bodySmall)
            }
        }
    }
}

@Composable
private fun VehicleSearchCard(query: String, results: List<com.dwar.app.core.network.Vehicle>?, onQuery: (String) -> Unit, onSearch: () -> Unit) {
    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Text(tr("Find a vehicle"), style = MaterialTheme.typography.titleMedium)
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedTextField(
                    value = query,
                    onValueChange = onQuery,
                    label = { Text(tr("Vehicle number")) },
                    singleLine = true,
                    keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Characters, imeAction = ImeAction.Search),
                    keyboardActions = KeyboardActions(onSearch = { onSearch() }),
                    modifier = Modifier.weight(1f),
                )
                OutlinedButton(onClick = onSearch, enabled = query.trim().length >= 2) { Text(tr("Search")) }
            }
            results?.let { list ->
                if (list.isEmpty()) Text(tr("No resident vehicle matches."), color = MaterialTheme.colorScheme.onSurfaceVariant)
                list.forEach { v ->
                    Text("${v.registrationNumber} · ${typeLabel(v.vehicleType)} · ${v.unitLabel}" + (v.description?.let { " · $it" } ?: ""), fontFamily = FontFamily.Monospace)
                }
            }
        }
    }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun WalkInScreen(community: GateCommunity, onBack: () -> Unit, onDone: (String) -> Unit, viewModel: WalkInViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val units by viewModel.units.collectAsStateWithLifecycle()
    var picking by rememberSaveable { mutableStateOf(false) }
    LaunchedEffect(community.communityId) { viewModel.bind(community) }
    LaunchedEffect(state.done) { state.done?.let(onDone) }

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(tr("New visitor")) },
                navigationIcon = { IconButton(onClick = onBack) { Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = tr("Back")) } },
            )
        },
    ) { padding ->
        Column(
            Modifier.fillMaxSize().padding(padding).imePadding().verticalScroll(rememberScrollState()).padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp),
        ) {
            Text(tr("The residents of the flat are asked to approve in the app."), color = MaterialTheme.colorScheme.onSurfaceVariant)
            Text(tr("Visitor photo (optional)"), style = MaterialTheme.typography.labelLarge)
            PhotoPicker(
                currentUrl = null,
                name = state.name,
                localUri = state.photoUri,
                uploading = state.photoUploading,
                onPicked = viewModel::onPhoto,
                onRemove = viewModel::removePhoto,
            )
            state.submitError?.let {
                Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.errorContainer)) {
                    Text(tr(it), color = MaterialTheme.colorScheme.onErrorContainer, modifier = Modifier.padding(12.dp))
                }
            }
            val interactions = remember { MutableInteractionSource() }
            LaunchedEffect(interactions) { interactions.interactions.collect { if (it is PressInteraction.Release) picking = true } }
            OutlinedTextField(
                value = state.unit?.label.orEmpty(),
                onValueChange = {},
                readOnly = true,
                label = { Text(tr("Flat")) },
                placeholder = { Text(tr("Search flat")) },
                trailingIcon = { Icon(Icons.Filled.ArrowDropDown, contentDescription = null) },
                isError = WalkInField.Unit in state.errors,
                supportingText = state.errors[WalkInField.Unit]?.let { { Text(tr(it)) } }
                    ?: state.unit?.takeIf { it.appResidents == 0 }?.let { { Text(tr("Nobody in this flat uses the app: call the resident.")) } },
                interactionSource = interactions,
                singleLine = true,
                modifier = Modifier.fillMaxWidth(),
            )
            Text(tr("Visitor type"), style = MaterialTheme.typography.labelLarge)
            ChoiceChips(VISITOR_TYPES, state.visitorType, ::typeLabel, viewModel::onType)
            OutlinedTextField(
                value = state.name,
                onValueChange = viewModel::onName,
                label = { Text(tr("Visitor name")) },
                isError = WalkInField.Name in state.errors,
                supportingText = state.errors[WalkInField.Name]?.let { { Text(tr(it)) } },
                keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Words, imeAction = ImeAction.Next),
                singleLine = true,
                modifier = Modifier.fillMaxWidth(),
            )
            OutlinedTextField(
                value = state.phone,
                onValueChange = viewModel::onPhone,
                label = { Text(tr("Phone (optional)")) },
                isError = WalkInField.Phone in state.errors,
                supportingText = state.errors[WalkInField.Phone]?.let { { Text(tr(it)) } },
                keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Phone, imeAction = ImeAction.Next),
                singleLine = true,
                modifier = Modifier.fillMaxWidth(),
            )
            OutlinedTextField(
                value = state.company,
                onValueChange = viewModel::onCompany,
                label = { Text(tr("Company (optional)")) },
                keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Words, imeAction = ImeAction.Next),
                singleLine = true,
                modifier = Modifier.fillMaxWidth(),
            )
            OutlinedTextField(
                value = state.vehicle,
                onValueChange = viewModel::onVehicle,
                label = { Text(tr("Vehicle number (optional)")) },
                keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Characters, imeAction = ImeAction.Done),
                singleLine = true,
                modifier = Modifier.fillMaxWidth(),
            )
            Row(verticalAlignment = Alignment.CenterVertically) {
                Text(tr("People"), modifier = Modifier.weight(1f))
                Stepper(state.guests, viewModel::onGuests)
            }
            if (state.visitorType == "DELIVERY") {
                Row(verticalAlignment = Alignment.CenterVertically) {
                    Text(tr("Leave the parcel at the gate (the resident gets a collection code)"), modifier = Modifier.weight(1f))
                    Switch(checked = state.leaveAtGate, onCheckedChange = viewModel::onLeaveAtGate)
                }
            }
            Button(onClick = viewModel::submit, enabled = !state.isSubmitting && !state.photoUploading, modifier = Modifier.fillMaxWidth().padding(top = 8.dp).height(52.dp)) {
                if (state.isSubmitting) CircularProgressIndicator(Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                else Text(if (state.leaveAtGate) tr("Record parcel") else tr("Ask resident"))
            }
        }
    }

    if (picking) {
        SearchablePickerDialog(
            title = tr("Search flat"),
            state = units,
            itemKey = { it.unitId },
            itemLabel = { it.label },
            itemSupportingText = { if (it.appResidents == 0) tr("Nobody in this flat uses the app") else tr("{{count}} residents use the app", "count" to it.appResidents) },
            selectedKey = state.unit?.unitId,
            onQueryChange = viewModel::onUnitSearch,
            onLoadMore = viewModel::loadMoreUnits,
            onRetry = viewModel::retryUnits,
            onSelect = {
                viewModel.onUnit(it)
                picking = false
            },
            onDismiss = { picking = false },
        )
    }
}
