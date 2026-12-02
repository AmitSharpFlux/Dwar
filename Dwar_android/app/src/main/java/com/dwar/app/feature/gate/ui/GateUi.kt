package com.dwar.app.feature.gate.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.FilterChip
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.repeatOnLifecycle
import com.dwar.app.core.designsystem.DwarColors
import com.dwar.app.core.i18n.AppText
import com.dwar.app.core.i18n.tr
import kotlinx.coroutines.delay
import java.time.OffsetDateTime
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

/** How often gate screens refresh themselves while visible (no push notifications yet). */
const val GATE_REFRESH_MILLIS = 10_000L

/** Runs [action] now and then every [intervalMillis] while the screen is resumed; stops in the background. */
@Composable
fun PollWhileResumed(intervalMillis: Long = GATE_REFRESH_MILLIS, action: () -> Unit) {
    val lifecycle = LocalLifecycleOwner.current.lifecycle
    val latest by rememberUpdatedState(action)
    LaunchedEffect(lifecycle) {
        lifecycle.repeatOnLifecycle(Lifecycle.State.RESUMED) {
            while (true) {
                latest()
                delay(intervalMillis)
            }
        }
    }
}

/** Shows a view model's English notice in the snackbar, translated, then clears it. */
@Composable
fun NoticeEffect(notice: String?, snackbar: SnackbarHostState, onShown: () -> Unit) {
    LaunchedEffect(notice) {
        notice?.let {
            snackbar.showSnackbar(tr(it))
            onShown()
        }
    }
}

private val statusLabels = mapOf(
    "PENDING_APPROVAL" to "Waiting for resident",
    "APPROVED" to "Approved",
    "DENIED" to "Denied",
    "EXPIRED" to "No answer",
    "CHECKED_IN" to "Inside",
    "CHECKED_OUT" to "Left",
    "AT_GATE" to "Parcel at gate",
    "COLLECTED" to "Collected",
    "ACTIVE" to "Active",
    "UPCOMING" to "Upcoming",
    "USED" to "Used",
    "CANCELLED" to "Cancelled",
    "OPEN" to "Open",
    "ACKNOWLEDGED" to "Acknowledged",
    "RESOLVED" to "Resolved",
)

private val typeLabels = mapOf(
    "GUEST" to "Guest",
    "DELIVERY" to "Delivery",
    "CAB" to "Cab",
    "SERVICE" to "Service",
    "MAID" to "Maid",
    "COOK" to "Cook",
    "DRIVER" to "Driver",
    "NANNY" to "Nanny",
    "CAR_CLEANER" to "Car cleaner",
    "GARDENER" to "Gardener",
    "LAUNDRY" to "Laundry",
    "OTHER" to "Other",
    "CAR" to "Car",
    "BIKE" to "Bike",
    "SOS" to "SOS",
    "MEDICAL" to "Medical",
    "FIRE" to "Fire",
    "SECURITY" to "Security",
)

val VISITOR_TYPES = listOf("GUEST", "DELIVERY", "CAB", "SERVICE")
val HELP_CATEGORIES = listOf("MAID", "COOK", "DRIVER", "NANNY", "CAR_CLEANER", "GARDENER", "LAUNDRY", "OTHER")
val VEHICLE_TYPES = listOf("CAR", "BIKE", "OTHER")
val ALERT_TYPES = listOf("SOS", "MEDICAL", "FIRE", "SECURITY")

fun statusLabel(code: String) = tr(statusLabels[code] ?: code)
fun typeLabel(code: String) = tr(typeLabels[code] ?: code)

/** "27 Nov, 4:12 pm" in the phone's time zone and the app language. */
fun formatTime(iso: String?): String {
    if (iso.isNullOrBlank()) return "—"
    return runCatching {
        val locale = Locale.forLanguageTag(AppText.language.code + "-IN")
        OffsetDateTime.parse(iso).atZoneSameInstant(ZoneId.systemDefault()).format(DateTimeFormatter.ofPattern("d MMM, h:mm a", locale))
    }.getOrDefault(iso)
}

@Composable
fun StatusChip(status: String, modifier: Modifier = Modifier) {
    val (container, content) = when (status) {
        "APPROVED", "CHECKED_IN", "ACTIVE", "COLLECTED", "RESOLVED" -> DwarColors.ApprovedContainer to DwarColors.ApprovedContent
        "PENDING_APPROVAL", "AT_GATE", "UPCOMING", "ACKNOWLEDGED" -> DwarColors.PendingContainer to DwarColors.PendingContent
        "DENIED", "EXPIRED", "OPEN" -> DwarColors.RejectedContainer to DwarColors.RejectedContent
        else -> DwarColors.InactiveContainer to DwarColors.InactiveContent
    }
    Pill(statusLabel(status), container, content, modifier)
}

@Composable
fun Pill(text: String, container: Color, content: Color, modifier: Modifier = Modifier) {
    Text(
        text,
        color = content,
        style = MaterialTheme.typography.labelMedium,
        fontWeight = FontWeight.SemiBold,
        modifier = modifier.background(container, RoundedCornerShape(50)).padding(horizontal = 10.dp, vertical = 4.dp),
    )
}

/** A horizontally scrolling row of single-choice chips. */
@Composable
fun <T> ChoiceChips(options: List<T>, selected: T?, label: (T) -> String, onSelect: (T) -> Unit, enabled: Boolean = true) {
    Row(Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        options.forEach { option ->
            FilterChip(selected = option == selected, onClick = { onSelect(option) }, label = { Text(label(option)) }, enabled = enabled)
        }
    }
}

@Composable
fun SectionTitle(text: String, modifier: Modifier = Modifier) {
    Text(text, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.onSurfaceVariant, modifier = modifier.padding(top = 8.dp))
}

/** Visitor one-liner: "Guest · Swift Parcels · MH12AB1234 · 2 people". */
fun visitorDetails(type: String, company: String?, vehicle: String?, guests: Int): String =
    listOfNotNull(
        typeLabel(type),
        company,
        vehicle,
        if (guests > 1) tr("{{count}} people", "count" to guests) else null,
    ).joinToString(" · ")
