package com.dwar.app.feature.resident.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.dwar.app.core.designsystem.DwarColors
import com.dwar.app.core.i18n.tr

/**
 * Shows a Community approval status. The codes are the fixed workflow states enforced by the
 * Resident API (PENDING, APPROVED, REJECTED, INACTIVE); unknown codes are shown as sent.
 */
@Composable
fun ApprovalStatusChip(statusCode: String, modifier: Modifier = Modifier) {
    val (label, container, content) = when (statusCode.uppercase()) {
        "PENDING" -> Triple(tr("Pending review"), DwarColors.PendingContainer, DwarColors.PendingContent)
        "APPROVED" -> Triple(tr("Approved"), DwarColors.ApprovedContainer, DwarColors.ApprovedContent)
        "REJECTED" -> Triple(tr("Rejected"), DwarColors.RejectedContainer, DwarColors.RejectedContent)
        "INACTIVE" -> Triple(tr("Inactive"), DwarColors.InactiveContainer, DwarColors.InactiveContent)
        else -> Triple(statusCode, DwarColors.InactiveContainer, DwarColors.InactiveContent)
    }
    StatusPill(label, container, content, modifier)
}

@Composable
private fun StatusPill(label: String, container: Color, content: Color, modifier: Modifier) {
    Text(
        label,
        color = content,
        style = MaterialTheme.typography.labelMedium,
        fontWeight = FontWeight.SemiBold,
        modifier = modifier.background(container, RoundedCornerShape(50)).padding(horizontal = 10.dp, vertical = 4.dp),
    )
}
