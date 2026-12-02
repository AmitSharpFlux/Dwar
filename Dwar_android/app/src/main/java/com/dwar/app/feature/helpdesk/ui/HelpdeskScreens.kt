package com.dwar.app.feature.helpdesk.ui

import android.content.Context
import android.net.Uri
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.Star
import androidx.compose.material.icons.filled.StarBorder
import androidx.compose.material.icons.outlined.AttachFile
import androidx.compose.material.icons.outlined.CameraAlt
import androidx.compose.material.icons.outlined.PhotoLibrary
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.ExtendedFloatingActionButton
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Switch
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import coil.compose.AsyncImage
import com.dwar.app.core.designsystem.DwarColors
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.Ticket
import com.dwar.app.core.network.TicketAttachment
import com.dwar.app.core.network.TicketLabels
import com.dwar.app.core.network.TicketUpdate
import com.dwar.app.feature.files.cameraUri
import com.dwar.app.feature.files.fileLink
import com.dwar.app.feature.files.openFile
import com.dwar.app.feature.gate.ui.ChoiceChips
import com.dwar.app.feature.gate.ui.NoticeEffect
import com.dwar.app.feature.gate.ui.Pill
import com.dwar.app.feature.gate.ui.PollWhileResumed
import com.dwar.app.feature.gate.ui.formatTime
import com.dwar.app.feature.helpdesk.viewmodel.AttachmentDraft
import com.dwar.app.feature.helpdesk.viewmodel.HelpdeskListViewModel
import com.dwar.app.feature.helpdesk.viewmodel.MAX_ATTACHMENTS
import com.dwar.app.feature.helpdesk.viewmodel.NewTicketViewModel
import com.dwar.app.feature.helpdesk.viewmodel.TicketField
import com.dwar.app.feature.helpdesk.viewmodel.TicketViewModel

// ---------------------------------------------------------------- shared

@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun HelpdeskPage(
    title: String,
    onBack: () -> Unit,
    snackbar: SnackbarHostState,
    fab: @Composable () -> Unit = {},
    content: @Composable (PaddingValues) -> Unit,
) {
    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(title) },
                navigationIcon = { IconButton(onClick = onBack) { Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = tr("Back")) } },
            )
        },
        floatingActionButton = fab,
        snackbarHost = { SnackbarHost(snackbar) },
        content = content,
    )
}

@Composable
fun TicketStatusPill(status: String) {
    val (container, content) = when (status) {
        "OPEN" -> Color(0xFFE0F2FE) to Color(0xFF075985)
        "IN_PROGRESS" -> DwarColors.Indigo100 to DwarColors.Indigo600
        "ON_HOLD" -> DwarColors.PendingContainer to DwarColors.PendingContent
        "RESOLVED" -> DwarColors.ApprovedContainer to DwarColors.ApprovedContent
        else -> DwarColors.InactiveContainer to DwarColors.InactiveContent
    }
    Pill(tr(TicketLabels.status(status)), container, content)
}

@Composable
private fun TicketCard(ticket: Ticket, onClick: () -> Unit) {
    Card(Modifier.fillMaxWidth().clickable(onClick = onClick)) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                Text("#${ticket.number}", color = MaterialTheme.colorScheme.onSurfaceVariant, style = MaterialTheme.typography.labelLarge)
                Text(ticket.title, style = MaterialTheme.typography.titleMedium, maxLines = 1, overflow = TextOverflow.Ellipsis, modifier = Modifier.weight(1f))
            }
            Row(horizontalArrangement = Arrangement.spacedBy(6.dp), verticalAlignment = Alignment.CenterVertically) {
                TicketStatusPill(ticket.status)
                if (ticket.priority == "URGENT") Pill(tr("Urgent"), DwarColors.Rose600, Color.White)
                if (ticket.rating != null) Stars(ticket.rating)
            }
            Text(
                listOf(tr(TicketLabels.category(ticket.category)), tr(ticket.unitLabel), formatTime(ticket.lastActivityAt)).joinToString(" · "),
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
            )
        }
    }
}

@Composable
private fun Stars(rating: Int, onSelect: ((Int) -> Unit)? = null) {
    Row {
        (1..5).forEach { i ->
            val icon = if (i <= rating) Icons.Filled.Star else Icons.Filled.StarBorder
            val tint = if (i <= rating) Color(0xFFF59E0B) else MaterialTheme.colorScheme.outline
            if (onSelect == null) {
                Icon(icon, contentDescription = null, tint = tint, modifier = Modifier.size(16.dp))
            } else {
                IconButton(onClick = { onSelect(i) }) { Icon(icon, contentDescription = tr("{{rating}} out of 5", "rating" to i), tint = tint, modifier = Modifier.size(32.dp)) }
            }
        }
    }
}

private fun isPdf(context: Context, uri: Uri) = context.contentResolver.getType(uri) == "application/pdf"

/** Picked photos/PDFs with remove buttons, plus camera / gallery / file buttons. */
@Composable
private fun AttachmentsEditor(drafts: List<AttachmentDraft>, onAdd: (List<Uri>) -> Unit, onRemove: (Uri) -> Unit) {
    val context = LocalContext.current
    var pendingCamera by rememberSaveable { mutableStateOf<String?>(null) }
    val camera = rememberLauncherForActivityResult(ActivityResultContracts.TakePicture()) { saved ->
        val uri = pendingCamera?.let(Uri::parse)
        pendingCamera = null
        if (saved && uri != null) onAdd(listOf(uri))
    }
    val gallery = rememberLauncherForActivityResult(ActivityResultContracts.PickMultipleVisualMedia(MAX_ATTACHMENTS)) { uris -> if (uris.isNotEmpty()) onAdd(uris) }
    val document = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri -> uri?.let { onAdd(listOf(it)) } }
    Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
        if (drafts.isNotEmpty()) {
            Row(Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                drafts.forEach { d ->
                    Box(Modifier.size(72.dp)) {
                        if (d.isPdf) {
                            Box(
                                Modifier.size(72.dp).clip(RoundedCornerShape(8.dp)).background(DwarColors.RejectedContainer),
                                contentAlignment = Alignment.Center,
                            ) { Text("PDF", color = DwarColors.RejectedContent, fontWeight = FontWeight.Bold) }
                        } else {
                            AsyncImage(d.uri, null, contentScale = ContentScale.Crop, modifier = Modifier.size(72.dp).clip(RoundedCornerShape(8.dp)))
                        }
                        if (d.uploading) CircularProgressIndicator(Modifier.size(28.dp).align(Alignment.Center), strokeWidth = 3.dp)
                        Box(
                            Modifier.align(Alignment.TopEnd).padding(2.dp).size(22.dp).clip(RoundedCornerShape(11.dp))
                                .background(Color(0x99000000)).clickable { onRemove(d.uri) },
                            contentAlignment = Alignment.Center,
                        ) { Icon(Icons.Filled.Close, contentDescription = tr("Remove"), tint = Color.White, modifier = Modifier.size(14.dp)) }
                    }
                }
            }
        }
        if (drafts.size < MAX_ATTACHMENTS) {
            Row(Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedButton(onClick = {
                    val uri = cameraUri(context)
                    pendingCamera = uri.toString()
                    runCatching { camera.launch(uri) }.onFailure { pendingCamera = null }
                }) {
                    Icon(Icons.Outlined.CameraAlt, contentDescription = null)
                    Text(" " + tr("Camera"))
                }
                OutlinedButton(onClick = { gallery.launch(PickVisualMediaRequest(ActivityResultContracts.PickVisualMedia.ImageOnly)) }) {
                    Icon(Icons.Outlined.PhotoLibrary, contentDescription = null)
                    Text(" " + tr("Gallery"))
                }
                OutlinedButton(onClick = { document.launch(arrayOf("application/pdf")) }) {
                    Icon(Icons.Outlined.AttachFile, contentDescription = null)
                    Text(" PDF")
                }
            }
        }
    }
}

@Composable
private fun AttachmentThumbs(items: List<TicketAttachment>) {
    if (items.isEmpty()) return
    val context = LocalContext.current
    Row(Modifier.horizontalScroll(rememberScrollState()).padding(top = 6.dp), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        items.forEach { a ->
            val modifier = Modifier.size(80.dp).clip(RoundedCornerShape(8.dp))
                .border(1.dp, MaterialTheme.colorScheme.outlineVariant, RoundedCornerShape(8.dp))
                .clickable { openFile(context, a.url) }
            if (a.contentType.startsWith("image/")) {
                AsyncImage(fileLink(a.url), a.fileName, contentScale = ContentScale.Crop, modifier = modifier)
            } else {
                Box(modifier.background(DwarColors.RejectedContainer), contentAlignment = Alignment.Center) {
                    Text("PDF", color = DwarColors.RejectedContent, fontWeight = FontWeight.Bold)
                }
            }
        }
    }
}

// ---------------------------------------------------------------- my tickets

@Composable
fun HelpdeskScreen(onBack: () -> Unit, onNew: () -> Unit, onOpen: (String) -> Unit, viewModel: HelpdeskListViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    PollWhileResumed(30_000L) { if (state.page > 0) viewModel.reload() }
    HelpdeskPage(
        tr("Helpdesk"),
        onBack,
        snackbar,
        fab = {
            ExtendedFloatingActionButton(onClick = onNew, icon = { Icon(Icons.Filled.Add, contentDescription = null) }, text = { Text(tr("New complaint")) })
        },
    ) { padding ->
        LazyColumn(
            Modifier.fillMaxSize().padding(padding),
            contentPadding = PaddingValues(start = 16.dp, top = 16.dp, end = 16.dp, bottom = 96.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp),
        ) {
            item(key = "intro") {
                Text(
                    tr("Report a problem in your flat or the building. Staff are notified and you get updates here."),
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
            }
            if (state.page > 0 && state.items.isEmpty()) {
                item(key = "empty") { Text(tr("No complaints yet."), color = MaterialTheme.colorScheme.onSurfaceVariant) }
            }
            items(state.items, key = { it.id }) { ticket -> TicketCard(ticket) { onOpen(ticket.id) } }
            item(key = "footer") {
                when {
                    state.isLoading -> CircularProgressIndicator(Modifier.size(24.dp), strokeWidth = 2.dp)
                    state.error != null -> TextButton(onClick = viewModel::reload) { Text(tr(state.error!!) + " · " + tr("Retry")) }
                    state.hasMore -> LaunchedEffect(state.page) { viewModel.loadMore() }
                }
            }
        }
    }
}

// ---------------------------------------------------------------- new complaint

@Composable
fun NewTicketScreen(onBack: () -> Unit, onCreated: (String) -> Unit, viewModel: NewTicketViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val drafts by viewModel.attachments.drafts.collectAsStateWithLifecycle()
    val context = LocalContext.current
    val snackbar = remember { SnackbarHostState() }
    LaunchedEffect(state.created) { state.created?.let { onCreated(it.ticket.id) } }
    HelpdeskPage(tr("New complaint"), onBack, snackbar) { padding ->
        LazyColumn(
            Modifier.fillMaxSize().padding(padding).imePadding(),
            contentPadding = PaddingValues(16.dp),
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            item(key = "form") {
                Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
                    if (!state.isLoading && state.units.isEmpty()) {
                        Text(tr("You need an approved flat to raise complaints."), color = MaterialTheme.colorScheme.error)
                    }
                    if (state.units.size > 1) {
                        Text(tr("Flat"), style = MaterialTheme.typography.labelLarge)
                        ChoiceChips(state.units.map { it.unitId }, state.unitId, { id -> state.units.first { it.unitId == id }.label }, viewModel::onUnit)
                    }
                    Text(tr("Category"), style = MaterialTheme.typography.labelLarge)
                    ChoiceChips(TicketLabels.categories, state.category, { tr(TicketLabels.category(it)) }, viewModel::onCategory)
                    OutlinedTextField(
                        value = state.title,
                        onValueChange = viewModel::onTitle,
                        label = { Text(tr("What is the problem?")) },
                        placeholder = { Text(tr("e.g. Kitchen tap leaking")) },
                        isError = TicketField.Title in state.errors,
                        supportingText = state.errors[TicketField.Title]?.let { { Text(tr(it)) } },
                        keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences),
                        singleLine = true,
                        modifier = Modifier.fillMaxWidth(),
                    )
                    OutlinedTextField(
                        value = state.description,
                        onValueChange = viewModel::onDescription,
                        label = { Text(tr("Details")) },
                        placeholder = { Text(tr("Where exactly, since when, best time to visit…")) },
                        isError = TicketField.Description in state.errors,
                        supportingText = state.errors[TicketField.Description]?.let { { Text(tr(it)) } },
                        keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences),
                        minLines = 3,
                        modifier = Modifier.fillMaxWidth(),
                    )
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Column(Modifier.weight(1f)) {
                            Text(tr("Urgent"), style = MaterialTheme.typography.titleSmall)
                            Text(tr("Water leak, no power, lift stuck… Staff aim to fix it within 4 hours."), style = MaterialTheme.typography.bodySmall)
                        }
                        Switch(checked = state.urgent, onCheckedChange = viewModel::onUrgent)
                    }
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Column(Modifier.weight(1f)) {
                            Text(tr("Common area"), style = MaterialTheme.typography.titleSmall)
                            Text(tr("The problem is outside your flat (lift, garden, parking, corridor…)."), style = MaterialTheme.typography.bodySmall)
                        }
                        Switch(checked = state.commonArea, onCheckedChange = viewModel::onCommonArea)
                    }
                    Text(tr("Photos or PDF (optional)"), style = MaterialTheme.typography.labelLarge)
                    AttachmentsEditor(drafts, { uris -> viewModel.attachments.add(uris) { isPdf(context, it) } }, viewModel.attachments::remove)
                    state.error?.let {
                        Card(colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.errorContainer)) {
                            Text(tr(it), color = MaterialTheme.colorScheme.onErrorContainer, modifier = Modifier.padding(12.dp))
                        }
                    }
                    Button(
                        onClick = viewModel::submit,
                        enabled = !state.isSubmitting && state.unitId != null && drafts.none { it.uploading },
                        modifier = Modifier.fillMaxWidth().height(52.dp),
                    ) {
                        if (state.isSubmitting) CircularProgressIndicator(Modifier.size(20.dp), strokeWidth = 2.dp) else Text(tr("Submit complaint"))
                    }
                }
            }
        }
    }
}

// ---------------------------------------------------------------- one ticket

@Composable
fun TicketScreen(onBack: () -> Unit, viewModel: TicketViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val drafts by viewModel.attachments.drafts.collectAsStateWithLifecycle()
    val context = LocalContext.current
    val snackbar = remember { SnackbarHostState() }
    var reopening by remember { mutableStateOf(false) }
    var rating by remember { mutableIntStateOf(0) }
    var cancelling by remember { mutableStateOf(false) }
    NoticeEffect(state.notice, snackbar, viewModel::onNoticeShown)
    PollWhileResumed(30_000L) { viewModel.load() }
    val detail = state.detail
    HelpdeskPage(detail?.let { "#${it.ticket.number}" } ?: tr("Complaint"), onBack, snackbar) { padding ->
        if (detail == null) {
            Box(Modifier.fillMaxSize().padding(padding), contentAlignment = Alignment.Center) {
                if (state.isLoading) CircularProgressIndicator() else Text(tr(state.loadError ?: "Ticket not found."))
            }
            return@HelpdeskPage
        }
        val t = detail.ticket
        val a = detail.actions
        LazyColumn(
            Modifier.fillMaxSize().padding(padding).imePadding(),
            contentPadding = PaddingValues(16.dp),
            verticalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            item(key = "head") {
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Text(t.title, style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.SemiBold)
                        Row(horizontalArrangement = Arrangement.spacedBy(6.dp), verticalAlignment = Alignment.CenterVertically) {
                            TicketStatusPill(t.status)
                            if (t.priority == "URGENT") Pill(tr("Urgent"), DwarColors.Rose600, Color.White)
                            if (t.overdue) Pill(tr("Overdue"), DwarColors.RejectedContainer, DwarColors.RejectedContent)
                        }
                        Text(
                            listOf(tr(TicketLabels.category(t.category)), tr(t.unitLabel), formatTime(t.createdAt)).joinToString(" · "),
                            style = MaterialTheme.typography.bodySmall,
                            color = MaterialTheme.colorScheme.onSurfaceVariant,
                        )
                        Text(detail.description, style = MaterialTheme.typography.bodyLarge)
                        AttachmentThumbs(detail.attachments)
                    }
                }
            }
            if (a.canConfirm || a.canReopen) {
                item(key = "resolved") {
                    Card(colors = CardDefaults.cardColors(containerColor = DwarColors.ApprovedContainer), modifier = Modifier.fillMaxWidth()) {
                        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                            Text(
                                if (t.status == "RESOLVED") tr("Staff marked this as fixed. Is the problem solved?") else tr("Is the problem back?"),
                                color = DwarColors.ApprovedContent,
                                fontWeight = FontWeight.SemiBold,
                            )
                            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                                if (a.canReopen) OutlinedButton(onClick = { reopening = true }, enabled = !state.busy, modifier = Modifier.weight(1f)) { Text(tr("Reopen")) }
                                if (a.canConfirm) Button(onClick = viewModel::confirm, enabled = !state.busy, modifier = Modifier.weight(1f)) { Text(tr("Yes, it's fixed")) }
                            }
                        }
                    }
                }
            }
            if (a.canRate) {
                item(key = "rate") {
                    Card(Modifier.fillMaxWidth()) {
                        Column(Modifier.padding(16.dp), horizontalAlignment = Alignment.CenterHorizontally) {
                            Text(tr("How was the service?"), fontWeight = FontWeight.SemiBold)
                            Stars(rating) { rating = it }
                            if (rating > 0) Button(onClick = { viewModel.rate(rating, null) }, enabled = !state.busy) { Text(tr("Send rating")) }
                        }
                    }
                }
            }
            t.rating?.let { r ->
                item(key = "rated") {
                    Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        Text(tr("Your rating"), style = MaterialTheme.typography.labelLarge)
                        Stars(r)
                    }
                }
            }
            item(key = "timeline-title") { Text(tr("Updates"), style = MaterialTheme.typography.titleMedium) }
            items(detail.updates, key = { it.id }) { u -> UpdateRow(u) }
            if (a.canComment) {
                item(key = "reply") {
                    Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                        OutlinedTextField(
                            value = state.reply,
                            onValueChange = viewModel::onReply,
                            label = { Text(tr("Write a reply")) },
                            keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences),
                            minLines = 2,
                            modifier = Modifier.fillMaxWidth(),
                        )
                        AttachmentsEditor(drafts, { uris -> viewModel.attachments.add(uris) { isPdf(context, it) } }, viewModel.attachments::remove)
                        Button(
                            onClick = viewModel::sendReply,
                            enabled = state.reply.isNotBlank() && !state.busy && drafts.none { it.uploading },
                            modifier = Modifier.fillMaxWidth(),
                        ) { Text(tr("Send reply")) }
                    }
                }
            }
            if (a.canCancel) {
                item(key = "cancel") {
                    TextButton(onClick = { cancelling = true }, modifier = Modifier.fillMaxWidth()) {
                        Text(tr("Cancel this complaint"), color = MaterialTheme.colorScheme.error)
                    }
                }
            }
        }
    }

    if (reopening) {
        var reason by remember { mutableStateOf("") }
        AlertDialog(
            onDismissRequest = { reopening = false },
            title = { Text(tr("Reopen complaint")) },
            text = {
                OutlinedTextField(
                    value = reason,
                    onValueChange = { reason = it.take(2000) },
                    label = { Text(tr("What is still wrong?")) },
                    minLines = 2,
                    modifier = Modifier.fillMaxWidth(),
                )
            },
            confirmButton = {
                TextButton(enabled = reason.trim().length >= 3, onClick = {
                    viewModel.reopen(reason)
                    reopening = false
                }) { Text(tr("Reopen")) }
            },
            dismissButton = { TextButton(onClick = { reopening = false }) { Text(tr("Cancel")) } },
        )
    }
    if (cancelling) {
        AlertDialog(
            onDismissRequest = { cancelling = false },
            title = { Text(tr("Cancel this complaint?")) },
            text = { Text(tr("Staff will stop working on it.")) },
            confirmButton = {
                TextButton(onClick = {
                    viewModel.cancel()
                    cancelling = false
                }) { Text(tr("Cancel complaint")) }
            },
            dismissButton = { TextButton(onClick = { cancelling = false }) { Text(tr("Keep it")) } },
        )
    }
}

@Composable
private fun UpdateRow(u: TicketUpdate) {
    val text = when (u.kind) {
        "CREATED" -> tr("Complaint raised")
        "STATUS" -> tr("Status: {{status}}", "status" to tr(TicketLabels.status(u.toValue ?: "")))
        "ASSIGNED" -> tr("A staff member was assigned")
        "PRIORITY" -> tr("Priority: {{priority}}", "priority" to tr(TicketLabels.priority(u.toValue ?: "")))
        "RATED" -> tr("Rated {{rating}}/5", "rating" to (u.toValue ?: ""))
        else -> null
    }
    if (u.kind == "COMMENT") {
        val mine = !u.byStaff
        Card(
            Modifier.fillMaxWidth().padding(start = if (mine) 32.dp else 0.dp, end = if (mine) 0.dp else 32.dp),
            colors = CardDefaults.cardColors(containerColor = if (mine) MaterialTheme.colorScheme.primaryContainer else MaterialTheme.colorScheme.surfaceVariant),
        ) {
            Column(Modifier.padding(12.dp)) {
                Text("${tr(u.authorName)} · ${formatTime(u.createdAt)}", style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
                u.body?.let { Text(it, style = MaterialTheme.typography.bodyMedium) }
                AttachmentThumbs(u.attachments)
            }
        }
    } else {
        Column(Modifier.fillMaxWidth().padding(horizontal = 4.dp)) {
            Text("• ${text ?: u.kind} · ${formatTime(u.createdAt)}", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
            u.body?.let { Text(tr(it), style = MaterialTheme.typography.bodyMedium) }
        }
    }
}
