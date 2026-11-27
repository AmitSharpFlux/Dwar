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
import com.dwar.app.core.network.CommunityScope
import com.dwar.app.core.network.ResidentOverview
import com.dwar.app.core.network.UnitAssignment
import com.dwar.app.feature.resident.viewmodel.DashboardContent
import com.dwar.app.feature.resident.viewmodel.ResidentDashboardViewModel

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun ResidentDashboardScreen(
    viewModel: ResidentDashboardViewModel,
    onRegister: () -> Unit,
    onLogout: () -> Unit,
) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    var confirmLogout by rememberSaveable { mutableStateOf(false) }

    LaunchedEffect(state.notice) {
        state.notice?.let {
            snackbar.showSnackbar(it)
            viewModel.onNoticeShown()
        }
    }

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text("My home") },
                actions = {
                    IconButton(onClick = viewModel::refresh) { Icon(Icons.Filled.Refresh, contentDescription = "Refresh") }
                    IconButton(onClick = { confirmLogout = true }) { Icon(Icons.AutoMirrored.Filled.Logout, contentDescription = "Sign out") }
                },
            )
        },
        snackbarHost = { SnackbarHost(snackbar) },
    ) { padding ->
        Box(Modifier.fillMaxSize().padding(padding)) {
            when (val content = state.content) {
                DashboardContent.Loading -> CircularProgressIndicator(Modifier.align(Alignment.Center))
                DashboardContent.NotRegistered -> CenteredMessage(
                    title = "Register with your community",
                    body = "You don't have a resident profile yet. Choose your community and submit your details for approval.",
                    actionLabel = "Register",
                    onAction = onRegister,
                )
                is DashboardContent.Failed -> CenteredMessage(
                    title = "Couldn't load your home",
                    body = content.message,
                    actionLabel = "Try again",
                    onAction = viewModel::refresh,
                )
                is DashboardContent.Loaded -> PullToRefreshBox(isRefreshing = state.isRefreshing, onRefresh = viewModel::refresh) {
                    OverviewList(
                        overview = content.overview,
                        resubmittingScopeIds = state.resubmittingScopeIds,
                        onResubmit = viewModel::resubmit,
                        onRegister = onRegister,
                    )
                }
            }
        }
    }

    if (confirmLogout) {
        AlertDialog(
            onDismissRequest = { confirmLogout = false },
            title = { Text("Sign out?") },
            text = { Text("You'll need to sign in again to see your home.") },
            confirmButton = { TextButton(onClick = { confirmLogout = false; onLogout() }) { Text("Sign out") } },
            dismissButton = { TextButton(onClick = { confirmLogout = false }) { Text("Cancel") } },
        )
    }
}

@Composable
private fun OverviewList(
    overview: ResidentOverview,
    resubmittingScopeIds: Set<String>,
    onResubmit: (String) -> Unit,
    onRegister: () -> Unit,
) {
    LazyColumn(
        contentPadding = PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
        modifier = Modifier.fillMaxSize(),
    ) {
        item(key = "profile") { ProfileCard(overview) }

        item(key = "communities-title") { SectionTitle("Communities") }
        items(overview.communityScopes, key = { it.scopeId }) { scope ->
            CommunityScopeCard(scope, isResubmitting = scope.scopeId in resubmittingScopeIds, onResubmit = { onResubmit(scope.scopeId) })
        }
        item(key = "join") {
            OutlinedButton(onClick = onRegister, modifier = Modifier.fillMaxWidth()) { Text("Join another community") }
        }

        item(key = "units-title") { SectionTitle("My units") }
        if (overview.unitAssignments.isEmpty()) {
            item(key = "units-empty") {
                Text(
                    "No units assigned yet. Your community administrator assigns units after your registration is approved.",
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
            }
        } else {
            items(overview.unitAssignments, key = { it.assignmentId }) { UnitCard(it) }
        }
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
                    Text(scope.communityName.ifBlank { "Community" }, style = MaterialTheme.typography.titleMedium)
                    if (scope.organizationName.isNotBlank()) {
                        Text(scope.organizationName, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                }
                ApprovalStatusChip(scope.approvalStatusCode)
            }
            if (scope.approvalStatusCode.equals("REJECTED", ignoreCase = true) && !scope.rejectionReason.isNullOrBlank()) {
                Text("Reason: ${scope.rejectionReason}", style = MaterialTheme.typography.bodyMedium)
            }
            if ("RESUBMIT" in scope.allowedActions) {
                Button(onClick = onResubmit, enabled = !isResubmitting) {
                    if (isResubmitting) CircularProgressIndicator(Modifier.size(18.dp), strokeWidth = 2.dp) else Text("Resubmit for review")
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
                Text("Unit ${unit.unitNumber}", style = MaterialTheme.typography.titleMedium)
                val details = listOfNotNull(unit.buildingName, unit.floorNumber?.let { "Floor $it" }, unit.communityName.ifBlank { null })
                if (details.isNotEmpty()) {
                    Text(details.joinToString(" · "), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                }
            }
            if (unit.isPrimaryContact) Text("Primary contact", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.primary)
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
