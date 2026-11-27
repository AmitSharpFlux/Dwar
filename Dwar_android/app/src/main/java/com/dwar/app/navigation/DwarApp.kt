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
import com.dwar.app.feature.auth.ui.LoginScreen
import com.dwar.app.feature.auth.viewmodel.SessionState
import com.dwar.app.feature.auth.viewmodel.SessionViewModel
import com.dwar.app.feature.resident.ui.CommunityRegistrationScreen
import com.dwar.app.feature.resident.ui.ResidentDashboardScreen
import com.dwar.app.feature.resident.viewmodel.ResidentDashboardViewModel

private object Routes {
    const val DASHBOARD = "dashboard"
    const val REGISTER = "register"
}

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
            is SessionState.SignedIn -> androidx.compose.runtime.key(current.user.id) { SignedInNavHost(onLogout = sessionViewModel::logout) }
        }
    }
}

@Composable
private fun SignedInNavHost(onLogout: () -> Unit) {
    val navController = rememberNavController()
    NavHost(navController, startDestination = Routes.DASHBOARD) {
        composable(Routes.DASHBOARD) {
            ResidentDashboardScreen(
                viewModel = hiltViewModel<ResidentDashboardViewModel>(),
                onRegister = { navController.navigate(Routes.REGISTER) },
                onLogout = onLogout,
            )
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
        Text("Couldn't connect", style = MaterialTheme.typography.titleLarge)
        Text(message, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant, textAlign = TextAlign.Center)
        Button(onClick = onRetry) { Text("Try again") }
        TextButton(onClick = onSignOut) { Text("Sign out") }
    }
}
