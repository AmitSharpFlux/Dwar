package com.dwar.app.core.designsystem

import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color

/** Colors aligned with the web admin design tokens (indigo primary, slate neutrals, rose danger). */
object DwarColors {
    val Indigo600 = Color(0xFF4F46E5)
    val Indigo300 = Color(0xFFA5B4FC)
    val Indigo100 = Color(0xFFE0E7FF)
    val Slate50 = Color(0xFFF8FAFC)
    val Slate200 = Color(0xFFE2E8F0)
    val Slate500 = Color(0xFF64748B)
    val Slate800 = Color(0xFF1E293B)
    val Slate900 = Color(0xFF0F172A)
    val Rose600 = Color(0xFFE11D48)
    val Rose300 = Color(0xFFFDA4AF)

    // Approval status colors (container, content)
    val PendingContainer = Color(0xFFFEF3C7)
    val PendingContent = Color(0xFF92400E)
    val ApprovedContainer = Color(0xFFD1FAE5)
    val ApprovedContent = Color(0xFF065F46)
    val RejectedContainer = Color(0xFFFFE4E6)
    val RejectedContent = Color(0xFF9F1239)
    val InactiveContainer = Slate200
    val InactiveContent = Slate800
}

private val LightColors = lightColorScheme(
    primary = DwarColors.Indigo600,
    onPrimary = Color.White,
    primaryContainer = DwarColors.Indigo100,
    onPrimaryContainer = DwarColors.Slate900,
    background = DwarColors.Slate50,
    onBackground = DwarColors.Slate900,
    surface = Color.White,
    onSurface = DwarColors.Slate900,
    surfaceVariant = DwarColors.Slate50,
    onSurfaceVariant = DwarColors.Slate500,
    outline = DwarColors.Slate200,
    outlineVariant = DwarColors.Slate200,
    error = DwarColors.Rose600,
)

private val DarkColors = darkColorScheme(
    primary = DwarColors.Indigo300,
    onPrimary = DwarColors.Slate900,
    background = DwarColors.Slate900,
    surface = DwarColors.Slate800,
    error = DwarColors.Rose300,
)

@Composable
fun DwarTheme(darkTheme: Boolean = isSystemInDarkTheme(), content: @Composable () -> Unit) {
    MaterialTheme(colorScheme = if (darkTheme) DarkColors else LightColors, content = content)
}
