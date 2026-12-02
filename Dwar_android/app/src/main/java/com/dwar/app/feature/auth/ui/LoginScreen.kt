package com.dwar.app.feature.auth.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Visibility
import androidx.compose.material.icons.filled.VisibilityOff
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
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
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.core.i18n.LanguageButton
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.CurrentUser
import com.dwar.app.feature.auth.viewmodel.LoginViewModel

@Composable
fun LoginScreen(
    notice: String?,
    onSignedIn: (CurrentUser) -> Unit,
    viewModel: LoginViewModel = hiltViewModel(),
) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    var passwordVisible by rememberSaveable { mutableStateOf(false) }

    LaunchedEffect(state.signedInUser) {
        state.signedInUser?.let {
            viewModel.onSignedInHandled()
            onSignedIn(it)
        }
    }

    var forgotOpen by remember { mutableStateOf(false) }
    if (forgotOpen) {
        ForgotPasswordDialog(
            initialEmail = state.email,
            sending = state.resetSending,
            sent = state.resetSent,
            error = state.resetError,
            onSend = viewModel::forgotPassword,
            onClose = {
                forgotOpen = false
                viewModel.onResetDialogClosed()
            },
        )
    }

    Scaffold { padding ->
        Box(Modifier.fillMaxSize().padding(padding)) {
        LanguageButton(Modifier.align(Alignment.TopEnd).padding(12.dp))
        Column(
            Modifier.fillMaxSize().imePadding().verticalScroll(rememberScrollState()).padding(24.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center,
        ) {
            Text("Dwar", style = MaterialTheme.typography.displaySmall, fontWeight = FontWeight.Bold, color = MaterialTheme.colorScheme.primary)
            Text(tr("Sign in to your resident account"), style = MaterialTheme.typography.bodyLarge, color = MaterialTheme.colorScheme.onSurfaceVariant)
            Spacer(Modifier.height(32.dp))

            Column(Modifier.widthIn(max = 420.dp).fillMaxWidth(), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                val message = state.errorMessage ?: notice
                if (message != null) {
                    Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.errorContainer)) {
                        Text(tr(message), color = MaterialTheme.colorScheme.onErrorContainer, modifier = Modifier.padding(12.dp))
                    }
                }
                OutlinedTextField(
                    value = state.email,
                    onValueChange = viewModel::onEmailChange,
                    label = { Text(tr("Email")) },
                    isError = state.emailError != null,
                    supportingText = state.emailError?.let { { Text(tr(it)) } },
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email, imeAction = ImeAction.Next),
                    singleLine = true,
                    enabled = !state.isSubmitting,
                    modifier = Modifier.fillMaxWidth(),
                )
                OutlinedTextField(
                    value = state.password,
                    onValueChange = viewModel::onPasswordChange,
                    label = { Text(tr("Password")) },
                    isError = state.passwordError != null,
                    supportingText = state.passwordError?.let { { Text(tr(it)) } },
                    visualTransformation = if (passwordVisible) VisualTransformation.None else PasswordVisualTransformation(),
                    trailingIcon = {
                        IconButton(onClick = { passwordVisible = !passwordVisible }) {
                            Icon(
                                if (passwordVisible) Icons.Filled.VisibilityOff else Icons.Filled.Visibility,
                                contentDescription = tr(if (passwordVisible) "Hide password" else "Show password"),
                            )
                        }
                    },
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password, imeAction = ImeAction.Done),
                    keyboardActions = KeyboardActions(onDone = { viewModel.submit() }),
                    singleLine = true,
                    enabled = !state.isSubmitting,
                    modifier = Modifier.fillMaxWidth(),
                )
                Button(
                    onClick = viewModel::submit,
                    enabled = !state.isSubmitting,
                    modifier = Modifier.fillMaxWidth().height(48.dp),
                ) {
                    if (state.isSubmitting) CircularProgressIndicator(Modifier.size(20.dp), strokeWidth = 2.dp, color = MaterialTheme.colorScheme.onPrimary)
                    else Text(tr("Sign in"))
                }
                TextButton(onClick = { forgotOpen = true }, modifier = Modifier.align(Alignment.CenterHorizontally)) {
                    Text(tr("Forgot password?"))
                }
            }
        }
        }
    }
}

/** Sends a reset link by email. The link opens the Dwar website, where the new password is chosen. */
@Composable
private fun ForgotPasswordDialog(
    initialEmail: String,
    sending: Boolean,
    sent: Boolean,
    error: String?,
    onSend: (String) -> Unit,
    onClose: () -> Unit,
) {
    var email by remember { mutableStateOf(initialEmail) }
    AlertDialog(
        onDismissRequest = onClose,
        title = { Text(tr("Forgot password?")) },
        text = {
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                if (sent) {
                    Text(
                        tr(
                            "If an account exists for {{email}}, we have sent a link to reset the password. Check your inbox and spam folder.",
                            "email" to email.trim(),
                        ),
                    )
                } else {
                    Text(tr("Enter your account email and we will send you a link to choose a new password."))
                    OutlinedTextField(
                        value = email,
                        onValueChange = { email = it },
                        label = { Text(tr("Email")) },
                        isError = error != null,
                        supportingText = error?.let { { Text(tr(it)) } },
                        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email, imeAction = ImeAction.Send),
                        keyboardActions = KeyboardActions(onSend = { onSend(email) }),
                        singleLine = true,
                        enabled = !sending,
                        modifier = Modifier.fillMaxWidth(),
                    )
                }
            }
        },
        confirmButton = {
            if (sent) {
                TextButton(onClick = onClose) { Text(tr("OK")) }
            } else {
                TextButton(onClick = { onSend(email) }, enabled = !sending) {
                    Text(if (sending) tr("Sending…") else tr("Send reset link"))
                }
            }
        },
        dismissButton = { if (!sent) TextButton(onClick = onClose) { Text(tr("Cancel")) } },
    )
}
