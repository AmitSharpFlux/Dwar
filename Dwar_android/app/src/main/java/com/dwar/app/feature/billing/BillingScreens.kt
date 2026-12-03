package com.dwar.app.feature.billing

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.outlined.PictureAsPdf
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextDecoration
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.core.designsystem.DwarColors
import com.dwar.app.core.i18n.AppText
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.Bill
import com.dwar.app.feature.files.openFile
import com.dwar.app.feature.gate.ui.Pill
import com.dwar.app.feature.gate.ui.PollWhileResumed

@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun BillingPage(title: String, onBack: () -> Unit, content: @Composable (PaddingValues) -> Unit) {
    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(title) },
                navigationIcon = { IconButton(onClick = onBack) { Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = tr("Back")) } },
            )
        },
        content = content,
    )
}

@Composable
fun BillStatusPill(bill: Bill) {
    val (container, content) = when {
        bill.status == "PAID" -> DwarColors.ApprovedContainer to DwarColors.ApprovedContent
        bill.overdue -> DwarColors.RejectedContainer to DwarColors.RejectedContent
        bill.status == "PARTIALLY_PAID" -> DwarColors.PendingContainer to DwarColors.PendingContent
        bill.status == "CANCELLED" -> DwarColors.InactiveContainer to DwarColors.InactiveContent
        else -> Color(0xFFE0F2FE) to Color(0xFF075985)
    }
    Pill(if (bill.overdue) tr("Overdue") else tr(BillingFormat.status(bill.status)), container, content)
}

private val lang get() = AppText.language.code

// ---------------------------------------------------------------- overview

@Composable
fun MaintenanceScreen(onBack: () -> Unit, onOpen: (String) -> Unit, viewModel: MaintenanceViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    PollWhileResumed(60_000L) { viewModel.load() }
    BillingPage(tr("Maintenance"), onBack) { padding ->
        val data = state.data
        if (data == null) {
            Box(Modifier.fillMaxSize().padding(padding), contentAlignment = Alignment.Center) {
                if (state.isLoading) CircularProgressIndicator() else TextButton(onClick = viewModel::load) { Text(tr(state.error ?: "Retry") + " · " + tr("Retry")) }
            }
            return@BillingPage
        }
        LazyColumn(Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
            item(key = "due") {
                val overdue = data.overdueAmount > 0
                Card(
                    Modifier.fillMaxWidth(),
                    colors = CardDefaults.cardColors(
                        containerColor = when {
                            overdue -> DwarColors.RejectedContainer
                            data.totalDue > 0 -> MaterialTheme.colorScheme.primaryContainer
                            else -> DwarColors.ApprovedContainer
                        },
                    ),
                ) {
                    Column(Modifier.padding(20.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Text(tr("Total due"), style = MaterialTheme.typography.labelLarge)
                        Text(BillingFormat.money(data.totalDue), style = MaterialTheme.typography.headlineMedium, fontWeight = FontWeight.Bold)
                        when {
                            overdue -> Text(tr("{{amount}} is overdue", "amount" to BillingFormat.money(data.overdueAmount)), color = DwarColors.RejectedContent, fontWeight = FontWeight.SemiBold)
                            data.totalDue == 0.0 -> Text(tr("All paid. Thank you!"), color = DwarColors.ApprovedContent)
                        }
                    }
                }
            }
            data.paymentInstructions?.let { text ->
                item(key = "how") {
                    Card(Modifier.fillMaxWidth()) {
                        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                            Text(tr("How to pay"), style = MaterialTheme.typography.titleSmall)
                            Text(text, style = MaterialTheme.typography.bodyMedium)
                            Text(tr("The society office records your payment and you get a receipt here and by email."), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                        }
                    }
                }
            }
            item(key = "title") { Text(tr("Bills"), style = MaterialTheme.typography.titleMedium) }
            if (data.bills.isEmpty()) item(key = "empty") { Text(tr("No bills yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            items(data.bills, key = { it.id }) { bill ->
                Card(Modifier.fillMaxWidth().clickable { onOpen(bill.id) }) {
                    Row(Modifier.padding(16.dp), verticalAlignment = Alignment.CenterVertically) {
                        Column(Modifier.weight(1f), verticalArrangement = Arrangement.spacedBy(2.dp)) {
                            Text(BillingFormat.month(bill.period, lang), style = MaterialTheme.typography.titleMedium)
                            Text(
                                tr(bill.unitLabel) + " · " + tr("Due {{date}}", "date" to BillingFormat.date(bill.dueDate, lang)),
                                style = MaterialTheme.typography.bodySmall,
                                color = MaterialTheme.colorScheme.onSurfaceVariant,
                            )
                            BillStatusPill(bill)
                        }
                        Column(horizontalAlignment = Alignment.End) {
                            Text(BillingFormat.money(bill.total), style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                            if (bill.balance > 0 && bill.balance < bill.total) {
                                Text(tr("Balance {{amount}}", "amount" to BillingFormat.money(bill.balance)), style = MaterialTheme.typography.bodySmall)
                            }
                        }
                    }
                }
            }
        }
    }
}

// ---------------------------------------------------------------- one bill

@Composable
fun BillScreen(onBack: () -> Unit, viewModel: BillViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val context = LocalContext.current
    val detail = state.detail
    BillingPage(detail?.let { BillingFormat.month(it.bill.period, lang) } ?: tr("Bill"), onBack) { padding ->
        if (detail == null) {
            Box(Modifier.fillMaxSize().padding(padding), contentAlignment = Alignment.Center) {
                if (state.isLoading) CircularProgressIndicator() else Text(tr(state.error ?: "Bill not found."))
            }
            return@BillingPage
        }
        val b = detail.bill
        LazyColumn(Modifier.fillMaxSize().padding(padding), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
            item(key = "head") {
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            Column(Modifier.weight(1f)) {
                                Text(tr(b.unitLabel), style = MaterialTheme.typography.titleMedium)
                                Text(b.number, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                            }
                            BillStatusPill(b)
                        }
                        Fact(tr("Bill date"), BillingFormat.date(b.billDate, lang))
                        Fact(tr("Due date"), BillingFormat.date(b.dueDate, lang), if (b.overdue) DwarColors.RejectedContent else null)
                        Fact(tr("Area"), "${b.areaSqFt} sq ft × ${BillingFormat.money(b.ratePerSqFt)}")
                        HorizontalDivider(Modifier.padding(vertical = 4.dp))
                        detail.lines.forEach { line ->
                            Fact(if (line.kind == "LATE_FEE") tr("Late fee") else tr("Maintenance"), BillingFormat.money(line.amount))
                        }
                        Fact(tr("Total"), BillingFormat.money(b.total), bold = true)
                        Fact(tr("Paid"), BillingFormat.money(b.amountPaid))
                        Fact(tr("Balance due"), BillingFormat.money(b.balance), bold = true)
                        if (b.pdfUrl != null) {
                            OutlinedButton(onClick = { openFile(context, b.pdfUrl) }, modifier = Modifier.fillMaxWidth().padding(top = 6.dp)) {
                                Icon(Icons.Outlined.PictureAsPdf, contentDescription = null)
                                Text(" " + tr("Download bill (PDF)"))
                            }
                        }
                    }
                }
            }
            detail.cancelReason?.let { reason ->
                item(key = "cancelled") { Text(tr("Bill cancelled: {{reason}}", "reason" to reason), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            }
            if (b.balance > 0) detail.paymentInstructions?.let { text ->
                item(key = "how") {
                    Card(Modifier.fillMaxWidth()) {
                        Column(Modifier.padding(16.dp)) {
                            Text(tr("How to pay"), style = MaterialTheme.typography.titleSmall)
                            Text(text, style = MaterialTheme.typography.bodyMedium)
                        }
                    }
                }
            }
            item(key = "payments-title") { Text(tr("Payments"), style = MaterialTheme.typography.titleMedium) }
            if (detail.payments.isEmpty()) item(key = "no-payments") { Text(tr("No payments yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            items(detail.payments, key = { it.id }) { p ->
                Card(Modifier.fillMaxWidth()) {
                    Row(Modifier.padding(14.dp), verticalAlignment = Alignment.CenterVertically) {
                        Column(Modifier.weight(1f)) {
                            Text(
                                BillingFormat.money(p.amount),
                                fontWeight = FontWeight.SemiBold,
                                textDecoration = if (p.isVoided) TextDecoration.LineThrough else null,
                            )
                            Text(
                                listOfNotNull(BillingFormat.date(p.paidOn, lang), tr(BillingFormat.method(p.method)), p.receiptNumber).joinToString(" · "),
                                style = MaterialTheme.typography.bodySmall,
                            )
                            if (p.isVoided) Text(tr("Cancelled: {{reason}}", "reason" to (p.voidReason ?: "")), color = DwarColors.RejectedContent, style = MaterialTheme.typography.bodySmall)
                        }
                        if (p.receiptUrl != null) TextButton(onClick = { openFile(context, p.receiptUrl) }) { Text(tr("Receipt")) }
                    }
                }
            }
        }
    }
}

@Composable
private fun Fact(label: String, value: String, color: Color? = null, bold: Boolean = false) {
    Row(Modifier.fillMaxWidth()) {
        Text(label, Modifier.weight(1f), color = MaterialTheme.colorScheme.onSurfaceVariant)
        Text(value, color = color ?: MaterialTheme.colorScheme.onSurface, fontWeight = if (bold) FontWeight.Bold else FontWeight.Normal)
    }
}
