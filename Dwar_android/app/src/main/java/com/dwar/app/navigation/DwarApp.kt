package com.dwar.app.navigation

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import com.dwar.app.feature.billing.BillScreen
import com.dwar.app.feature.billing.MaintenanceScreen
import com.dwar.app.feature.helpdesk.ui.HelpdeskScreen
import com.dwar.app.feature.helpdesk.ui.NewTicketScreen
import com.dwar.app.feature.helpdesk.ui.TicketScreen
import androidx.navigation.NavType
import androidx.navigation.navArgument
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.CurrentUser
import com.dwar.app.feature.auth.ui.LoginScreen
import com.dwar.app.feature.auth.viewmodel.SessionState
import com.dwar.app.feature.auth.viewmodel.SessionViewModel
import com.dwar.app.feature.resident.ui.CommunityRegistrationScreen
import com.dwar.app.feature.resident.ui.ResidentDashboardScreen
import com.dwar.app.feature.resident.ui.GateNavigation
import com.dwar.app.feature.gate.ui.DailyHelpScreen
import com.dwar.app.feature.gate.ui.GuardHomeScreen
import com.dwar.app.feature.gate.ui.NotificationsScreen
import com.dwar.app.feature.gate.ui.PassesScreen
import com.dwar.app.feature.gate.ui.VehiclesScreen
import com.dwar.app.feature.gate.ui.VisitorHistoryScreen
import com.dwar.app.feature.gate.ui.WalkInScreen
import com.dwar.app.feature.gate.viewmodel.GuardViewModel
import com.dwar.app.feature.gate.viewmodel.ResidentGateViewModel
import androidx.compose.runtime.LaunchedEffect
import android.Manifest
import android.app.Activity
import android.content.pm.PackageManager
import android.os.Build
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.ui.platform.LocalContext
import androidx.core.content.ContextCompat
import com.dwar.app.feature.resident.viewmodel.ResidentDashboardViewModel

private object Routes {
    const val DASHBOARD = "dashboard"
    const val REGISTER = "register"
    const val GUARD = "guard"
    const val WALK_IN = "guard/walk-in"
    const val PASSES = "gate/passes"
    const val DAILY_HELP = "gate/daily-help"
    const val VEHICLES = "gate/vehicles"
    const val HISTORY = "gate/history"
    const val NOTIFICATIONS = "notifications"
    const val HELPDESK = "helpdesk"
    const val MAINTENANCE = "maintenance"
    const val BILL = "maintenance/bill/{id}"

    fun bill(id: String) = "maintenance/bill/$id"
    const val HELPDESK_NEW = "helpdesk/new"
    const val HELPDESK_TICKET = "helpdesk/ticket/{id}"

    fun ticket(id: String) = "helpdesk/ticket/$id"
}

/** Security staff (gate-entry permission) start on the gate desk; everyone else on the resident home. */
private const val GATE_ENTRY_MANAGE = "GATE_ENTRY_MANAGE"

/** Root: launch → session restore → login or the signed-in resident area. */
@Composable
fun DwarApp(sessionViewModel: SessionViewModel = hiltViewModel()) {
    val session by sessionViewModel.state.collectAsStateWithLifecycle()
    Surface(Modifier.fillMaxSize(), color = MaterialTheme.colorScheme.background) {
        when (val current = session) {
            SessionState.Restoring -> Box(Modifier.fillMaxSize()) { CircularProgressIndicator(Modifier.align(Alignment.Center)) }
            is SessionState.RestoreFailed -> RestoreFailed(current.message, onRetry = sessionViewModel::restore, onSignOut = sessionViewModel::logout)
            is SessionState.SignedOut -> LoginScreen(notice = current.notice, onSignedIn = sessionViewModel::onSignedIn)
            // Keyed on the user so a new sign-in always starts from a fresh back stack and fresh ViewModels.
            is SessionState.SignedIn -> androidx.compose.runtime.key(current.user.id) { SignedInNavHost(user = current.user, onLogout = sessionViewModel::logout) }
        }
    }
}

@Composable
private fun SignedInNavHost(user: CurrentUser, onLogout: () -> Unit) {
    val navController = rememberNavController()
    val start = if (GATE_ENTRY_MANAGE in user.permissions) Routes.GUARD else Routes.DASHBOARD
    val context = LocalContext.current
    // Android 13+ needs permission before push notifications can be shown.
    val notificationPermission = rememberLauncherForActivityResult(ActivityResultContracts.RequestPermission()) { }
    LaunchedEffect(Unit) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU &&
            ContextCompat.checkSelfPermission(context, Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED
        ) {
            notificationPermission.launch(Manifest.permission.POST_NOTIFICATIONS)
        }
        // Opened by tapping a notification: residents go to their notification list.
        val intent = (context as? Activity)?.intent
        if (intent?.hasExtra("notificationId") == true) {
            intent.removeExtra("notificationId")
            val entityId = intent.getStringExtra("entityId")
            val target = when (intent.getStringExtra("entityType")) {
                "HelpdeskTicket" -> entityId?.let(Routes::ticket)
                "Bill" -> entityId?.let(Routes::bill)
                else -> null
            }
            if (start == Routes.DASHBOARD) navController.navigate(target ?: Routes.NOTIFICATIONS)
        }
    }
    NavHost(navController, startDestination = start) {
        composable(Routes.DASHBOARD) {
            ResidentDashboardScreen(
                viewModel = hiltViewModel<ResidentDashboardViewModel>(),
                user = user,
                onRegister = { navController.navigate(Routes.REGISTER) },
                onLogout = onLogout,
                gate = hiltViewModel<ResidentGateViewModel>(),
                nav = GateNavigation(
                    onNotifications = { navController.navigate(Routes.NOTIFICATIONS) },
                    onPasses = { navController.navigate(Routes.PASSES) },
                    onDailyHelp = { navController.navigate(Routes.DAILY_HELP) },
                    onVehicles = { navController.navigate(Routes.VEHICLES) },
                    onHistory = { navController.navigate(Routes.HISTORY) },
                    onHelpdesk = { navController.navigate(Routes.HELPDESK) },
                    onMaintenance = { navController.navigate(Routes.MAINTENANCE) },
                ),
            )
        }
        composable(Routes.GUARD) {
            GuardHomeScreen(
                viewModel = hiltViewModel<GuardViewModel>(),
                onNewVisitor = { navController.navigate(Routes.WALK_IN) },
                onLogout = onLogout,
            )
        }
        composable(Routes.WALK_IN) { entry ->
            val guardEntry = remember(entry) { navController.getBackStackEntry(Routes.GUARD) }
            val guard = hiltViewModel<GuardViewModel>(guardEntry)
            val community = guard.state.collectAsStateWithLifecycle().value.community
            if (community == null) {
                LaunchedEffect(Unit) { navController.popBackStack() }
            } else {
                WalkInScreen(
                    community = community,
                    onBack = { navController.popBackStack() },
                    onDone = { message ->
                        guard.showNotice(message)
                        guard.refresh()
                        navController.popBackStack(Routes.GUARD, inclusive = false)
                    },
                )
            }
        }
        composable(Routes.PASSES) { PassesScreen(onBack = { navController.popBackStack() }) }
        composable(Routes.DAILY_HELP) { DailyHelpScreen(onBack = { navController.popBackStack() }) }
        composable(Routes.VEHICLES) { VehiclesScreen(onBack = { navController.popBackStack() }) }
        composable(Routes.HISTORY) { VisitorHistoryScreen(onBack = { navController.popBackStack() }) }
        composable(Routes.NOTIFICATIONS) {
            NotificationsScreen(
                onBack = { navController.popBackStack() },
                onOpenTicket = { navController.navigate(Routes.ticket(it)) },
                onOpenBill = { navController.navigate(Routes.bill(it)) },
            )
        }
        composable(Routes.MAINTENANCE) {
            MaintenanceScreen(onBack = { navController.popBackStack() }, onOpen = { navController.navigate(Routes.bill(it)) })
        }
        composable(Routes.BILL, arguments = listOf(navArgument("id") { type = NavType.StringType })) {
            BillScreen(onBack = { navController.popBackStack() })
        }
        composable(Routes.HELPDESK) {
            HelpdeskScreen(
                onBack = { navController.popBackStack() },
                onNew = { navController.navigate(Routes.HELPDESK_NEW) },
                onOpen = { navController.navigate(Routes.ticket(it)) },
            )
        }
        composable(Routes.HELPDESK_NEW) {
            NewTicketScreen(
                onBack = { navController.popBackStack() },
                onCreated = { id ->
                    navController.navigate(Routes.ticket(id)) { popUpTo(Routes.HELPDESK) }
                },
            )
        }
        composable(Routes.HELPDESK_TICKET, arguments = listOf(navArgument("id") { type = NavType.StringType })) {
            TicketScreen(onBack = { navController.popBackStack() })
        }
        composable(Routes.REGISTER) { entry ->
            val dashboardEntry = remember(entry) { navController.getBackStackEntry(Routes.DASHBOARD) }
            val dashboard = hiltViewModel<ResidentDashboardViewModel>(dashboardEntry)
            CommunityRegistrationScreen(
                onBack = { navController.popBackStack() },
                onSubmitted = {
                    dashboard.refresh()
                    dashboard.showNotice("Registration submitted. An administrator will review it.")
                    navController.popBackStack(Routes.DASHBOARD, inclusive = false)
                },
            )
        }
    }
}

@Composable
private fun RestoreFailed(message: String, onRetry: () -> Unit, onSignOut: () -> Unit) {
    Column(
        Modifier.fillMaxSize().padding(32.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(12.dp, Alignment.CenterVertically),
    ) {
        Text(tr("Couldn't connect"), style = MaterialTheme.typography.titleLarge)
        Text(tr(message), style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant, textAlign = TextAlign.Center)
        Button(onClick = onRetry) { Text(tr("Try again")) }
        TextButton(onClick = onSignOut) { Text(tr("Sign out")) }
    }
}
