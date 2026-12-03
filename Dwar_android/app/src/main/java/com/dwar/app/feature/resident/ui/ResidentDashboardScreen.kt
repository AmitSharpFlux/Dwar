package com.dwar.app.feature.resident.ui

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
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.filled.Apartment
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.material3.pulltorefresh.PullToRefreshBox
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.feature.files.MyFilesCard
import com.dwar.app.core.i18n.LanguageIconButton
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.CommunityScope
import com.dwar.app.core.network.CurrentUser
import com.dwar.app.core.network.ResidentOverview
import com.dwar.app.core.network.UnitAssignment
import com.dwar.app.feature.resident.viewmodel.DashboardContent
import com.dwar.app.feature.resident.viewmodel.NoProfileGuidance
import com.dwar.app.feature.resident.viewmodel.ResidentDashboardViewModel
import com.dwar.app.feature.resident.viewmodel.canSelfRegister
import androidx.compose.material.icons.filled.Notifications
import androidx.compose.material3.Badge
import androidx.compose.material3.BadgedBox
import com.dwar.app.core.network.GateVisit
import com.dwar.app.feature.gate.ui.DenyDialog
import com.dwar.app.feature.gate.ui.NoticeEffect
import com.dwar.app.feature.gate.ui.PollWhileResumed
import com.dwar.app.feature.gate.ui.ResidentGateSection
import com.dwar.app.feature.gate.ui.SosDialog
import com.dwar.app.feature.gate.viewmodel.ResidentGateViewModel
import com.dwar.app.feature.resident.viewmodel.noProfileGuidance

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun ResidentDashboardScreen(
    viewModel: ResidentDashboardViewModel,
    user: CurrentUser?,
    onRegister: () -> Unit,
    onLogout: () -> Unit,
    gate: ResidentGateViewModel,
    nav: GateNavigation,
) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val gateState by gate.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    var confirmLogout by rememberSaveable { mutableStateOf(false) }
    var denying by remember { mutableStateOf<GateVisit?>(null) }
    var sos by rememberSaveable { mutableStateOf(false) }
    NoticeEffect(gateState.notice, snackbar, gate::onNoticeShown)
    // Visitors waiting and the unread count refresh every 10 seconds while the home screen is open.
    PollWhileResumed { gate.refresh() }

    LaunchedEffect(state.notice) {
        state.notice?.let {
            snackbar.showSnackbar(tr(it))
            viewModel.onNoticeShown()
        }
    }

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(tr("My home")) },
                actions = {
                    LanguageIconButton()
                    IconButton(onClick = nav.onNotifications) {
                        BadgedBox(badge = { if (gateState.unread > 0) Badge { Text(if (gateState.unread > 99) "99+" else gateState.unread.toString()) } }) {
                            Icon(Icons.Filled.Notifications, contentDescription = tr("Notifications"))
                        }
                    }
                    IconButton(onClick = { viewModel.refresh(); gate.refresh() }) { Icon(Icons.Filled.Refresh, contentDescription = tr("Refresh")) }
                    IconButton(onClick = { confirmLogout = true }) { Icon(Icons.AutoMirrored.Filled.Logout, contentDescription = tr("Sign out")) }
                },
            )
        },
        snackbarHost = { SnackbarHost(snackbar) },
    ) { padding ->
        Box(Modifier.fillMaxSize().padding(padding)) {
            when (val content = state.content) {
                DashboardContent.Loading -> CircularProgressIndicator(Modifier.align(Alignment.Center))
                DashboardContent.NotRegistered -> NoResidentProfile(user, onRegister = onRegister, onSignOut = { confirmLogout = true })
                is DashboardContent.Failed -> CenteredMessage(
                    title = tr("Couldn't load your home"),
                    body = tr(content.message),
                    actionLabel = tr("Try again"),
                    onAction = viewModel::refresh,
                )
                is DashboardContent.Loaded -> PullToRefreshBox(isRefreshing = state.isRefreshing, onRefresh = viewModel::refresh) {
                    OverviewList(
                        overview = content.overview,
                        resubmittingScopeIds = state.resubmittingScopeIds,
                        onResubmit = viewModel::resubmit,
                        onRegister = onRegister,
                        canRegister = user?.canSelfRegister() ?: true,
                        filesSection = { MyFilesCard(name = content.overview.profile.firstName, snackbar = snackbar) },
                        gateSection = {
                            ResidentGateSection(
                                state = gateState,
                                onApprove = gate::approve,
                                onDeny = { denying = it },
                                onPreApprove = nav.onPasses,
                                onDailyHelp = nav.onDailyHelp,
                                onVehicles = nav.onVehicles,
                                onHistory = nav.onHistory,
                                onHelpdesk = nav.onHelpdesk,
                                onMaintenance = nav.onMaintenance,
                                onSos = { sos = true },
                            )
                        },
                    )
                }
            }
        }
    }

    denying?.let { visit -> DenyDialog(visit, onDismiss = { denying = null }, onDeny = { reason -> gate.deny(visit.id, reason); denying = null }) }
    if (sos) SosDialog(onDismiss = { sos = false }, onSend = { type, message -> gate.raiseAlert(type, message); sos = false })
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
private fun OverviewList(
    overview: ResidentOverview,
    resubmittingScopeIds: Set<String>,
    onResubmit: (String) -> Unit,
    onRegister: () -> Unit,
    canRegister: Boolean,
    filesSection: @Composable () -> Unit,
    gateSection: @Composable () -> Unit,
) {
    // Gate features need a flat: an approved registration with a unit assigned.
    val hasApprovedFlat = overview.unitAssignments.isNotEmpty() && overview.communityScopes.any { it.approvalStatusCode.equals("APPROVED", ignoreCase = true) }
    LazyColumn(
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
        modifier = Modifier.fillMaxSize(),
    ) {
        item(key = "profile") { ProfileCard(overview) }
        if (hasApprovedFlat) item(key = "gate") { gateSection() }

        item(key = "communities-title") { SectionTitle(tr("Communities")) }
        items(overview.communityScopes, key = { it.scopeId }) { scope ->
            CommunityScopeCard(scope, isResubmitting = scope.scopeId in resubmittingScopeIds, onResubmit = { onResubmit(scope.scopeId) })
        }
        if (canRegister) item(key = "join") {
            OutlinedButton(onClick = onRegister, modifier = Modifier.fillMaxWidth()) { Text(tr("Join another community")) }
        }

        item(key = "units-title") { SectionTitle(tr("My units")) }
        if (overview.unitAssignments.isEmpty()) {
            item(key = "units-empty") {
                Text(
                    tr("No units assigned yet. Your community administrator assigns units after your registration is approved."),
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
            }
        } else {
            items(overview.unitAssignments, key = { it.assignmentId }) { UnitCard(it) }
        }

        item(key = "files-title") { SectionTitle(tr("Photo and documents")) }
        item(key = "files") { filesSection() }
    }
}

@Composable
private fun ProfileCard(overview: ResidentOverview) {
    val profile = overview.profile
    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Text("${profile.firstName} ${profile.lastName}", style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.SemiBold)
            // The API omits contact fields unless the user may view them.
            profile.email?.let { Text(it, style = MaterialTheme.typography.bodyMedium) }
            profile.phone?.let { Text(it, style = MaterialTheme.typography.bodyMedium) }
        }
    }
}

@Composable
private fun CommunityScopeCard(scope: CommunityScope, isResubmitting: Boolean, onResubmit: () -> Unit) {
    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Column(Modifier.weight(1f)) {
                    Text(scope.communityName.ifBlank { tr("Community") }, style = MaterialTheme.typography.titleMedium)
                    if (scope.organizationName.isNotBlank()) {
                        Text(scope.organizationName, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                }
                ApprovalStatusChip(scope.approvalStatusCode)
            }
            if (scope.approvalStatusCode.equals("REJECTED", ignoreCase = true) && !scope.rejectionReason.isNullOrBlank()) {
                Text(tr("Reason: {{reason}}", "reason" to scope.rejectionReason), style = MaterialTheme.typography.bodyMedium)
            }
            if ("RESUBMIT" in scope.allowedActions) {
                Button(onClick = onResubmit, enabled = !isResubmitting) {
                    if (isResubmitting) CircularProgressIndicator(Modifier.size(18.dp), strokeWidth = 2.dp) else Text(tr("Resubmit for review"))
                }
            }
        }
    }
}

@Composable
private fun UnitCard(unit: UnitAssignment) {
    Card(Modifier.fillMaxWidth()) {
        Row(Modifier.padding(16.dp), verticalAlignment = Alignment.CenterVertically) {
            Icon(Icons.Filled.Apartment, contentDescription = null, tint = MaterialTheme.colorScheme.primary)
            Spacer(Modifier.size(12.dp))
            Column(Modifier.weight(1f)) {
                Text(tr("Unit {{number}}", "number" to unit.unitNumber), style = MaterialTheme.typography.titleMedium)
                val details = listOfNotNull(unit.buildingName, unit.floorNumber?.let { tr("Floor {{floor}}", "floor" to it) }, unit.communityName.ifBlank { null })
                if (details.isNotEmpty()) {
                    Text(details.joinToString(" · "), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
            }
            if (unit.isPrimaryContact) Text(tr("Primary contact"), style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
        }
    }
}

/** Shown when the signed-in account has no resident profile. Staff accounts get an explanation instead of a registration prompt. */
@Composable
private fun NoResidentProfile(user: CurrentUser?, onRegister: () -> Unit, onSignOut: () -> Unit) {
    val guidance = noProfileGuidance(user)
    Column(
        Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(32.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center,
    ) {
        val (title, body) = when (guidance) {
            NoProfileGuidance.Register -> tr("Register with your community") to
                tr("You don't have a resident profile yet. Choose your community and submit your details for approval.")
            NoProfileGuidance.StaffAccount -> tr("This app is for residents") to
                tr("This is a staff account ({{role}}) without a resident profile. Manage residents, buildings and units in the Dwar web admin panel.", "role" to user?.roles?.joinToString { tr(it) }.orEmpty().ifBlank { tr("Staff") })
            NoProfileGuidance.NoAccess -> tr("No resident access") to
                tr("This account can't register as a resident. Ask your community administrator to give you the Resident role.")
        }
        Text(title, style = MaterialTheme.typography.titleLarge, textAlign = TextAlign.Center)
        Spacer(Modifier.height(8.dp))
        Text(body, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant, textAlign = TextAlign.Center)
        user?.let {
            Spacer(Modifier.height(12.dp))
            Text(tr("Signed in as {{email}}", "email" to it.email), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant, textAlign = TextAlign.Center)
        }
        Spacer(Modifier.height(20.dp))
        when (guidance) {
            NoProfileGuidance.Register -> Button(onClick = onRegister) { Text(tr("Register")) }
            NoProfileGuidance.StaffAccount -> {
                Button(onClick = onSignOut) { Text(tr("Sign in with a resident account")) }
                if (user?.canSelfRegister() == true) TextButton(onClick = onRegister) { Text(tr("I also live here: register as a resident")) }
            }
            NoProfileGuidance.NoAccess -> Button(onClick = onSignOut) { Text(tr("Sign out")) }
        }
    }
}

@Composable
private fun SectionTitle(text: String) {
    Text(text, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.onSurfaceVariant, modifier = Modifier.padding(top = 8.dp))
}

@Composable
private fun CenteredMessage(title: String, body: String, actionLabel: String, onAction: () -> Unit) {
    Column(
        Modifier.fillMaxSize().padding(32.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center,
    ) {
        Text(title, style = MaterialTheme.typography.titleLarge, textAlign = TextAlign.Center)
        Spacer(Modifier.height(8.dp))
        Text(body, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant, textAlign = TextAlign.Center)
        Spacer(Modifier.height(20.dp))
        Button(onClick = onAction) { Text(actionLabel) }
    }
}

/** Where the gate shortcuts on the resident home lead. */
data class GateNavigation(
    val onNotifications: () -> Unit,
    val onPasses: () -> Unit,
    val onDailyHelp: () -> Unit,
    val onVehicles: () -> Unit,
    val onHistory: () -> Unit,
    val onHelpdesk: () -> Unit = {},
    val onMaintenance: () -> Unit = {},
)
