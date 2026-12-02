package com.dwar.app.core.i18n

import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.ArrowDropDown
import androidx.compose.material.icons.filled.Check
import androidx.compose.material.icons.filled.Language
import androidx.compose.material.icons.filled.Translate
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp

/** Labelled language button (login screen): shows the current language and opens the list. */
@Composable
fun LanguageButton(modifier: Modifier = Modifier) {
    var open by rememberSaveable { mutableStateOf(false) }
    Box(modifier) {
        OutlinedButton(onClick = { open = true }) {
            Icon(Icons.Filled.Language, contentDescription = null, modifier = Modifier.size(18.dp))
            Spacer(Modifier.width(8.dp))
            Text(AppText.language.nativeName)
            Icon(Icons.Filled.ArrowDropDown, contentDescription = tr("Change language"))
        }
        LanguageMenu(expanded = open, onDismiss = { open = false })
    }
}

/** Compact language button for top app bars. */
@Composable
fun LanguageIconButton() {
    var open by rememberSaveable { mutableStateOf(false) }
    Box {
        IconButton(onClick = { open = true }) { Icon(Icons.Filled.Translate, contentDescription = tr("Change language")) }
        LanguageMenu(expanded = open, onDismiss = { open = false })
    }
}

@Composable
private fun LanguageMenu(expanded: Boolean, onDismiss: () -> Unit) {
    val context = LocalContext.current
    DropdownMenu(expanded = expanded, onDismissRequest = onDismiss) {
        AppLanguage.entries.forEach { lang ->
            val selected = lang == AppText.language
            DropdownMenuItem(
                text = { Text(lang.nativeName, color = if (selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurface) },
                trailingIcon = if (selected) ({ Icon(Icons.Filled.Check, contentDescription = tr("Selected"), tint = MaterialTheme.colorScheme.primary) }) else null,
                onClick = {
                    AppText.changeLanguage(context, lang)
                    onDismiss()
                },
            )
        }
    }
}
