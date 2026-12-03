package com.dwar.app.feature.gate.ui

import android.content.Intent
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.DirectionsCar
import androidx.compose.material.icons.filled.DoneAll
import androidx.compose.material.icons.filled.Build
import androidx.compose.material.icons.filled.Receipt
import androidx.compose.material.icons.filled.History
import androidx.compose.material.icons.filled.Inventory2
import androidx.compose.material.icons.filled.People
import androidx.compose.material.icons.filled.PersonAdd
import androidx.compose.material.icons.filled.Share
import androidx.compose.material.icons.filled.Warning
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedCard
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.feature.files.PhotoPicker
import com.dwar.app.feature.files.RemotePhoto
import com.dwar.app.core.designsystem.DwarColors
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.GatePass
import com.dwar.app.core.network.GateUnit
import com.dwar.app.core.network.GateVisit
import com.dwar.app.feature.gate.viewmodel.DailyHelpViewModel
import com.dwar.app.feature.gate.viewmodel.NotificationsViewModel
import com.dwar.app.feature.gate.viewmodel.PassField
import com.dwar.app.feature.gate.viewmodel.PassValidity
import com.dwar.app.feature.gate.viewmodel.PassesViewModel
import com.dwar.app.feature.gate.viewmodel.ResidentGateUiState
import com.dwar.app.feature.gate.viewmodel.VehiclesViewModel
import com.dwar.app.feature.gate.viewmodel.VisitorHistoryViewModel

// ---------------------------------------------------------------- home section

/** Gate block on the resident home: requests to answer, parcels at the gate, quick actions and the SOS button. */
@Composable
fun ResidentGateSection(
    state: ResidentGateUiState,
    onApprove: (String) -> Unit,
    onDeny: (GateVisit) -> Unit,
    onPreApprove: () -> Unit,
    onDailyHelp: () -> Unit,
    onVehicles: () -> Unit,
    onHistory: () -> Unit,
    onSos: () -> Unit,
    onHelpdesk: () -> Unit = {},
    onMaintenance: () -> Unit = {},
) {
    Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
        state.waiting.forEach { visit ->
            if (visit.status == "AT_GATE") ParcelCard(visit) else ApprovalCard(visit, busy = visit.id in state.busy, onApprove = { onApprove(visit.id) }, onDeny = { onDeny(visit) })
        }
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            QuickAction(Icons.Filled.PersonAdd, tr("Pre-approve"), onPreApprove, Modifier.weight(1f))
            QuickAction(Icons.Filled.People, tr("Daily help"), onDailyHelp, Modifier.weight(1f))
        }
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            QuickAction(Icons.Filled.DirectionsCar, tr("Vehicles"), onVehicles, Modifier.weight(1f))
            QuickAction(Icons.Filled.History, tr("Visitor history"), onHistory, Modifier.weight(1f))
        }
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            QuickAction(Icons.Filled.Receipt, tr("Maintenance"), onMaintenance, Modifier.weight(1f))
            QuickAction(Icons.Filled.Build, tr("Helpdesk"), onHelpdesk, Modifier.weight(1f))
        }
        Button(
            onClick = onSos,
            enabled = !state.isRaisingAlert,
            colors = ButtonDefaults.buttonColors(containerColor = DwarColors.Rose600),
            modifier = Modifier.fillMaxWidth().height(52.dp),
        ) {
            Icon(Icons.Filled.Warning, contentDescription = null)
            Spacer(Modifier.width(8.dp))
            Text(tr("Emergency (SOS)"), fontWeight = FontWeight.Bold)
        }
    }
}

@Composable
private fun QuickAction(icon: ImageVector, label: String, onClick: () -> Unit, modifier: Modifier) {
    OutlinedCard(onClick = onClick, modifier = modifier) {
        Row(Modifier.padding(horizontal = 12.dp, vertical = 14.dp), verticalAlignment = Alignment.CenterVertically) {
            Icon(icon, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
            Spacer(Modifier.width(10.dp))
            Text(label, style = MaterialTheme.typography.labelLarge)
        }
    }
}

@Composable
private fun ApprovalCard(visit: GateVisit, busy: Boolean, onApprove: () -> Unit, onDeny: () -> Unit) {
    Card(Modifier.fillMaxWidth(), colors = CardDefaults.cardColors(containerColor = DwarColors.PendingContainer)) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Text(tr("{{type}} at the gate", "type" to typeLabel(visit.visitorType)), style = MaterialTheme.typography.labelLarge, color = DwarColors.PendingContent)
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                // The guard's photo helps decide: tap it to see it full size.
                if (visit.photoUrl != null) RemotePhoto(visit.photoUrl, visit.visitorName, 72.dp)
                Column(Modifier.weight(1f)) {
                    Text(visit.visitorName, style = MaterialTheme.typography.titleLarge)
                    Text(
                        listOfNotNull(visit.company, visit.visitorPhone, visit.vehicleNumber, visit.unitLabel, formatTime(visit.requestedAt)).joinToString(" · "),
                        style = MaterialTheme.typography.bodyMedium,
                    )
                }
            }
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.padding(top = 4.dp)) {
                OutlinedButton(onClick = onDeny, enabled = !busy, modifier = Modifier.weight(1f)) { Text(tr("Deny")) }
                Button(onClick = onApprove, enabled = !busy, modifier = Modifier.weight(1f)) {
                    if (busy) CircularProgressIndicator(Modifier.size(18.dp), strokeWidth = 2.dp) else Text(tr("Approve"))
                }
            }
        }
    }
}

@Composable
private fun ParcelCard(visit: GateVisit) {
    Card(Modifier.fillMaxWidth()) {
        Row(Modifier.padding(16.dp), verticalAlignment = Alignment.CenterVertically) {
            Icon(Icons.Filled.Inventory2, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
            Spacer(Modifier.width(12.dp))
            Column(Modifier.weight(1f)) {
                Text(tr("Parcel at the gate"), style = MaterialTheme.typography.titleMedium)
                Text("${visit.company ?: visit.visitorName} · ${visit.unitLabel}", style = MaterialTheme.typography.bodySmall)
                Text(tr("Collection code"), style = MaterialTheme.typography.labelSmall, modifier = Modifier.padding(top = 4.dp))
                Text(visit.collectionCode ?: "—", fontFamily = FontFamily.Monospace, fontSize = 24.sp, fontWeight = FontWeight.Bold, letterSpacing = 4.sp)
            }
        }
    }
}

@Composable
fun DenyDialog(visit: GateVisit, onDismiss: () -> Unit, onDeny: (String?) -> Unit) {
    var reason by rememberSaveable { mutableStateOf("") }
    AlertDialog(
        onDismissRequest = onDismiss,
        title = { Text(tr("Deny entry?")) },
        text = {
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Text(tr("{{name}} will not be let in. The guard will be told.", "name" to visit.visitorName))
                OutlinedTextField(value = reason, onValueChange = { reason = it.take(500) }, label = { Text(tr("Reason (optional)")) }, modifier = Modifier.fillMaxWidth())
            }
        },
        confirmButton = { TextButton(onClick = { onDeny(reason) }) { Text(tr("Deny")) } },
        dismissButton = { TextButton(onClick = onDismiss) { Text(tr("Cancel")) } },
    )
}

@Composable
fun SosDialog(onDismiss: () -> Unit, onSend: (String, String?) -> Unit) {
    var type by rememberSaveable { mutableStateOf("SOS") }
    var message by rememberSaveable { mutableStateOf("") }
    AlertDialog(
        onDismissRequest = onDismiss,
        icon = { Icon(Icons.Filled.Warning, contentDescription = null, tint = DwarColors.Rose600) },
        title = { Text(tr("Send an emergency alert?")) },
        text = {
            Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Text(tr("Security at the gate is alerted immediately with your flat number."))
                ChoiceChips(ALERT_TYPES, type, ::typeLabel, { type = it })
                OutlinedTextField(value = message, onValueChange = { message = it.take(500) }, label = { Text(tr("Message (optional)")) }, modifier = Modifier.fillMaxWidth())
            }
        },
        confirmButton = {
            Button(onClick = { onSend(type, message) }, colors = ButtonDefaults.buttonColors(containerColor = DwarColors.Rose600)) { Text(tr("Send alert")) }
        },
        dismissButton = { TextButton(onClick = onDismiss) { Text(tr("Cancel")) } },
    )
}

// ---------------------------------------------------------------- shared scaffold for sub-pages

@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun GatePage(title: String, onBack: () -> Unit, snackbar: SnackbarHostState, actions: @Composable () -> Unit = {}, content: @Composable (PaddingValues) -> Unit) {
    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(title) },
                navigationIcon = { IconButton(onClick = onBack) { Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = tr("Back")) } },
                actions = { actions() },
            )
        },
        snackbarHost = { SnackbarHost(snackbar) },
        content = content,
    )
}

@Composable
private fun UnitChoice(units: List<GateUnit>, selected: String?, onSelect: (String) -> Unit) {
    if (units.size > 1) {
        Text(tr("Flat"), style = MaterialTheme.typography.labelLarge)
        ChoiceChips(units.map { it.unitId }, selected, { id -> units.first { it.unitId == id }.label }, onSelect)
    }
}

@Composable
private fun NoFlat() {
    Text(tr("You need an approved flat to use the gate features. Your community administrator assigns flats after approving your registration."), color = MaterialTheme.colorScheme.onSurfaceVariant)
}

// ---------------------------------------------------------------- pre-approvals

@Composable
fun PassesScreen(onBack: () -> Unit, viewModel: PassesViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    val context = LocalContext.current
    NoticeEffect(state.notice, snackbar, viewModel::onNoticeShown)
    val share = { pass: GatePass ->
        val text = tr(
            "Your entry code for {{flat}} is {{code}}. Show it at the gate. Valid until {{until}}.",
            "flat" to pass.unitLabel,
            "code" to pass.code,
            "until" to formatTime(pass.validUntil),
        )
        context.startActivity(Intent.createChooser(Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT, text), tr("Share code")))
    }
    GatePage(tr("Pre-approve visitors"), onBack, snackbar) { padding ->
        LazyColumn(Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
            item(key = "form") {
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                        Text(tr("New pre-approval"), style = MaterialTheme.typography.titleMedium)
                        Text(tr("Your visitor shows the code at the gate and walks in without a call."), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                        if (!state.isLoading && state.units.isEmpty()) NoFlat()
                        UnitChoice(state.units, state.unitId, viewModel::onUnit)
                        ChoiceChips(VISITOR_TYPES, state.visitorType, ::typeLabel, viewModel::onType)
                        OutlinedTextField(
                            value = state.name,
                            onValueChange = viewModel::onName,
                            label = { Text(tr("Visitor name")) },
                            isError = PassField.Name in state.errors,
                            supportingText = state.errors[PassField.Name]?.let { { Text(tr(it)) } },
                            keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Words),
                            singleLine = true,
                            modifier = Modifier.fillMaxWidth(),
                        )
                        OutlinedTextField(
                            value = state.phone,
                            onValueChange = viewModel::onPhone,
                            label = { Text(tr("Phone (optional)")) },
                            isError = PassField.Phone in state.errors,
                            supportingText = state.errors[PassField.Phone]?.let { { Text(tr(it)) } },
                            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Phone),
                            singleLine = true,
                            modifier = Modifier.fillMaxWidth(),
                        )
                        if (state.visitorType != "GUEST") {
                            OutlinedTextField(value = state.company, onValueChange = viewModel::onCompany, label = { Text(tr("Company (optional)")) }, singleLine = true, modifier = Modifier.fillMaxWidth())
                        }
                        Text(tr("Valid"), style = MaterialTheme.typography.labelLarge)
                        ChoiceChips(PassValidity.entries, state.validity, { validityLabel(it) }, viewModel::onValidity)
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            Text(tr("Entries allowed"), modifier = Modifier.weight(1f))
                            Stepper(state.maxEntries, viewModel::onMaxEntries)
                        }
                        Button(onClick = viewModel::create, enabled = !state.isSaving && state.units.isNotEmpty(), modifier = Modifier.fillMaxWidth().height(48.dp)) {
                            if (state.isSaving) CircularProgressIndicator(Modifier.size(20.dp), strokeWidth = 2.dp) else Text(tr("Create pre-approval"))
                        }
                    }
                }
            }
            item(key = "list-title") { SectionTitle(tr("My pre-approvals")) }
            if (!state.isLoading && state.passes.isEmpty()) item(key = "empty") { Text(tr("No pre-approvals yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            items(state.passes, key = { it.id }) { pass ->
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            Column(Modifier.weight(1f)) {
                                Text(pass.visitorName, style = MaterialTheme.typography.titleMedium)
                                Text(visitorDetails(pass.visitorType, pass.company, null, 1) + " · " + pass.unitLabel, style = MaterialTheme.typography.bodySmall)
                            }
                            StatusChip(pass.status)
                        }
                        Text(pass.code, fontFamily = FontFamily.Monospace, fontSize = 26.sp, fontWeight = FontWeight.Bold, letterSpacing = 4.sp)
                        Text("${formatTime(pass.validFrom)} → ${formatTime(pass.validUntil)} · ${tr("Entries used")}: ${pass.usedEntries}/${pass.maxEntries}", style = MaterialTheme.typography.bodySmall)
                        if (pass.status == "ACTIVE" || pass.status == "UPCOMING") {
                            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                                OutlinedButton(onClick = { share(pass) }) {
                                    Icon(Icons.Filled.Share, contentDescription = null, modifier = Modifier.size(18.dp))
                                    Spacer(Modifier.width(6.dp))
                                    Text(tr("Share code"))
                                }
                                TextButton(onClick = { viewModel.cancel(pass.id) }) { Text(tr("Cancel pass")) }
                            }
                        }
                    }
                }
            }
        }
    }
    state.created?.let { pass ->
        AlertDialog(
            onDismissRequest = viewModel::onCreatedShown,
            title = { Text(tr("Pre-approval created")) },
            text = {
                Column(horizontalAlignment = Alignment.CenterHorizontally, modifier = Modifier.fillMaxWidth()) {
                    Text(tr("Share this code with {{name}}:", "name" to pass.visitorName))
                    Text(pass.code, fontFamily = FontFamily.Monospace, fontSize = 36.sp, fontWeight = FontWeight.Bold, letterSpacing = 6.sp, modifier = Modifier.padding(vertical = 12.dp))
                    Text("${tr("Valid until")} ${formatTime(pass.validUntil)}", style = MaterialTheme.typography.bodySmall)
                }
            },
            confirmButton = { Button(onClick = { share(pass); viewModel.onCreatedShown() }) { Text(tr("Share code")) } },
            dismissButton = { TextButton(onClick = viewModel::onCreatedShown) { Text(tr("Close")) } },
        )
    }
}

private fun validityLabel(v: PassValidity) =
    when (v) {
        PassValidity.Next4Hours -> tr("Next 4 hours")
        PassValidity.Today -> tr("Today")
        PassValidity.Tomorrow -> tr("Tomorrow")
        PassValidity.Next7Days -> tr("Next 7 days")
    }

// ---------------------------------------------------------------- daily help

@Composable
fun DailyHelpScreen(onBack: () -> Unit, viewModel: DailyHelpViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    var removing by remember { mutableStateOf<com.dwar.app.core.network.DailyHelp?>(null) }
    NoticeEffect(state.notice, snackbar, viewModel::onNoticeShown)
    GatePage(tr("Daily help"), onBack, snackbar) { padding ->
        LazyColumn(Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
            item(key = "form") {
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                        Text(tr("Add daily help"), style = MaterialTheme.typography.titleMedium)
                        Text(tr("They get a 6-digit passcode for the gate. You are told when they come and go."), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                        if (!state.isLoading && state.units.isEmpty()) NoFlat()
                        UnitChoice(state.units, state.unitId, viewModel::onUnit)
                        ChoiceChips(HELP_CATEGORIES, state.category, ::typeLabel, viewModel::onCategory)
                        OutlinedTextField(
                            value = state.name,
                            onValueChange = viewModel::onName,
                            label = { Text(tr("Name")) },
                            isError = state.nameError != null,
                            supportingText = state.nameError?.let { { Text(tr(it)) } },
                            keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Words),
                            singleLine = true,
                            modifier = Modifier.fillMaxWidth(),
                        )
                        OutlinedTextField(
                            value = state.phone,
                            onValueChange = viewModel::onPhone,
                            label = { Text(tr("Phone (optional)")) },
                            isError = state.phoneError != null,
                            supportingText = state.phoneError?.let { { Text(tr(it)) } } ?: { Text(tr("If they already work in your community, use the same phone number to link them.")) },
                            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Phone),
                            singleLine = true,
                            modifier = Modifier.fillMaxWidth(),
                        )
                        Text(tr("Photo (helps guards recognise them)"), style = MaterialTheme.typography.labelLarge)
                        PhotoPicker(
                            currentUrl = null,
                            name = state.name,
                            localUri = state.photoUri,
                            uploading = state.photoUploading,
                            onPicked = viewModel::onPhoto,
                            onRemove = viewModel::removePhoto,
                            size = 64.dp,
                        )
                        Button(onClick = viewModel::add, enabled = !state.isSaving && !state.photoUploading && state.units.isNotEmpty(), modifier = Modifier.fillMaxWidth().height(48.dp)) {
                            if (state.isSaving) CircularProgressIndicator(Modifier.size(20.dp), strokeWidth = 2.dp) else Text(tr("Add daily help"))
                        }
                    }
                }
            }
            item(key = "title") { SectionTitle(tr("My daily help")) }
            if (!state.isLoading && state.helpers.isEmpty()) item(key = "empty") { Text(tr("No daily help added yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            items(state.helpers, key = { it.id }) { help ->
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                            RemotePhoto(help.photoUrl, help.name, 44.dp)
                            Column(Modifier.weight(1f)) {
                                Text(help.name, style = MaterialTheme.typography.titleMedium)
                                Text(listOfNotNull(typeLabel(help.category), help.phone).joinToString(" · "), style = MaterialTheme.typography.bodySmall)
                            }
                            if (help.isInside) StatusChip("CHECKED_IN")
                        }
                        Text("${tr("Passcode")}: ${help.passcode}", fontFamily = FontFamily.Monospace, fontWeight = FontWeight.Bold)
                        help.lastCheckIn?.let { Text("${tr("Last")}: ${formatTime(it)}", style = MaterialTheme.typography.bodySmall) }
                        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                            OutlinedButton(onClick = { viewModel.showAttendance(help) }) { Text(tr("Attendance")) }
                            TextButton(onClick = { removing = help }) { Text(tr("Remove")) }
                        }
                    }
                }
            }
        }
    }
    removing?.let { help ->
        AlertDialog(
            onDismissRequest = { removing = null },
            title = { Text(tr("Remove daily help?")) },
            text = { Text(tr("{{name}} will no longer be able to enter for your flat.", "name" to help.name)) },
            confirmButton = { TextButton(onClick = { viewModel.remove(help); removing = null }) { Text(tr("Remove")) } },
            dismissButton = { TextButton(onClick = { removing = null }) { Text(tr("Cancel")) } },
        )
    }
    state.attendanceFor?.let { help ->
        AlertDialog(
            onDismissRequest = viewModel::hideAttendance,
            title = { Text("${tr("Attendance")}: ${help.name}") },
            text = {
                Box(Modifier.height(320.dp)) {
                    val list = state.attendance
                    when {
                        list == null -> CircularProgressIndicator(Modifier.align(Alignment.Center))
                        list.isEmpty() -> Text(tr("No visits recorded yet."))
                        else -> LazyColumn {
                            items(list, key = { it.id }) { a ->
                                Text("${formatTime(a.checkedInAt)} → ${a.checkedOutAt?.let(::formatTime) ?: tr("Inside")}", modifier = Modifier.padding(vertical = 6.dp))
                                HorizontalDivider()
                            }
                        }
                    }
                }
            },
            confirmButton = { TextButton(onClick = viewModel::hideAttendance) { Text(tr("Close")) } },
        )
    }
}

// ---------------------------------------------------------------- vehicles

@Composable
fun VehiclesScreen(onBack: () -> Unit, viewModel: VehiclesViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    NoticeEffect(state.notice, snackbar, viewModel::onNoticeShown)
    GatePage(tr("My vehicles"), onBack, snackbar) { padding ->
        LazyColumn(Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
            item(key = "form") {
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                        Text(tr("Add a vehicle"), style = MaterialTheme.typography.titleMedium)
                        Text(tr("Guards can find your flat from the number plate."), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                        if (!state.isLoading && state.units.isEmpty()) NoFlat()
                        UnitChoice(state.units, state.unitId, viewModel::onUnit)
                        ChoiceChips(VEHICLE_TYPES, state.type, ::typeLabel, viewModel::onType)
                        OutlinedTextField(
                            value = state.number,
                            onValueChange = viewModel::onNumber,
                            label = { Text(tr("Vehicle number")) },
                            placeholder = { Text("MH12AB1234") },
                            isError = state.numberError != null,
                            supportingText = state.numberError?.let { { Text(tr(it)) } },
                            keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Characters),
                            singleLine = true,
                            modifier = Modifier.fillMaxWidth(),
                        )
                        OutlinedTextField(value = state.description, onValueChange = viewModel::onDescription, label = { Text(tr("Description (optional)")) }, singleLine = true, modifier = Modifier.fillMaxWidth())
                        Button(onClick = viewModel::add, enabled = !state.isSaving && state.units.isNotEmpty(), modifier = Modifier.fillMaxWidth().height(48.dp)) {
                            if (state.isSaving) CircularProgressIndicator(Modifier.size(20.dp), strokeWidth = 2.dp) else Text(tr("Add vehicle"))
                        }
                    }
                }
            }
            if (!state.isLoading && state.vehicles.isEmpty()) item(key = "empty") { Text(tr("No vehicles added yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            items(state.vehicles, key = { it.id }) { v ->
                Card(Modifier.fillMaxWidth()) {
                    Row(Modifier.padding(16.dp), verticalAlignment = Alignment.CenterVertically) {
                        Icon(Icons.Filled.DirectionsCar, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
                        Spacer(Modifier.width(12.dp))
                        Column(Modifier.weight(1f)) {
                            Text(v.registrationNumber, fontFamily = FontFamily.Monospace, style = MaterialTheme.typography.titleMedium)
                            Text(listOfNotNull(typeLabel(v.vehicleType), v.description, v.unitLabel).joinToString(" · "), style = MaterialTheme.typography.bodySmall)
                        }
                        TextButton(onClick = { viewModel.remove(v) }) { Text(tr("Remove")) }
                    }
                }
            }
        }
    }
}

// ---------------------------------------------------------------- visitor history

@Composable
fun VisitorHistoryScreen(onBack: () -> Unit, viewModel: VisitorHistoryViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    GatePage(tr("Visitor history"), onBack, snackbar) { padding ->
        LazyColumn(Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
            if (state.page > 0 && state.items.isEmpty()) item(key = "empty") { Text(tr("No visitors yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            items(state.items, key = { it.id }) { v ->
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                            RemotePhoto(v.photoUrl, v.visitorName, 40.dp)
                            Column(Modifier.weight(1f)) {
                                Text(v.visitorName, style = MaterialTheme.typography.titleMedium)
                                Text(visitorDetails(v.visitorType, v.company, v.vehicleNumber, v.guestCount), style = MaterialTheme.typography.bodySmall)
                            }
                            StatusChip(v.status)
                        }
                        Text("${v.unitLabel} · ${formatTime(v.requestedAt)}" + (v.checkedOutAt?.let { " → " + formatTime(it) } ?: ""), style = MaterialTheme.typography.bodySmall)
                        if (v.source == "PRE_APPROVED") Text(tr("Pre-approved"), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
                    }
                }
            }
            item(key = "footer") { ListFooter(state.isLoading, state.error, state.hasMore, viewModel::loadMore) }
        }
    }
}

@Composable
private fun ListFooter(isLoading: Boolean, error: String?, hasMore: Boolean, onMore: () -> Unit) {
    Box(Modifier.fillMaxWidth().padding(8.dp), contentAlignment = Alignment.Center) {
        when {
            isLoading -> CircularProgressIndicator(Modifier.size(24.dp), strokeWidth = 2.dp)
            error != null -> TextButton(onClick = onMore) { Text(tr(error) + " · " + tr("Retry")) }
            hasMore -> LaunchedEffect(Unit) { onMore() }
        }
    }
}

// ---------------------------------------------------------------- notifications

@Composable
fun NotificationsScreen(
    onBack: () -> Unit,
    onOpenTicket: (String) -> Unit = {},
    onOpenBill: (String) -> Unit = {},
    viewModel: NotificationsViewModel = hiltViewModel(),
) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    GatePage(
        tr("Notifications"),
        onBack,
        snackbar,
        actions = { IconButton(onClick = viewModel::markAllRead) { Icon(Icons.Filled.DoneAll, contentDescription = tr("Mark all as read")) } },
    ) { padding ->
        LazyColumn(Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            if (state.page > 0 && state.items.isEmpty()) item(key = "empty") { Text(tr("No notifications yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            items(state.items, key = { it.id }) { n ->
                val unread = n.readAt == null
                Card(
                    Modifier.fillMaxWidth().clickable {
                        viewModel.open(n)
                        if (n.relatedEntityType == "HelpdeskTicket") onOpenTicket(n.relatedEntityId)
                        if (n.relatedEntityType == "Bill") onOpenBill(n.relatedEntityId)
                    },
                    colors = CardDefaults.cardColors(containerColor = if (unread) MaterialTheme.colorScheme.primaryContainer else MaterialTheme.colorScheme.surfaceVariant),
                ) {
                    Column(Modifier.padding(14.dp), verticalArrangement = Arrangement.spacedBy(2.dp)) {
                        Text(tr(n.title), style = MaterialTheme.typography.titleSmall, fontWeight = if (unread) FontWeight.Bold else FontWeight.Normal)
                        Text(n.message, style = MaterialTheme.typography.bodyMedium)
                        Text(formatTime(n.createdAt), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                }
            }
            item(key = "footer") { ListFooter(state.isLoading, state.error, state.hasMore, viewModel::loadMore) }
        }
    }
}
