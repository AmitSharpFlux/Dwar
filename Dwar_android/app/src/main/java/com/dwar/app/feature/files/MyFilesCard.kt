package com.dwar.app.feature.files

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.rememberScrollState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Description
import androidx.compose.material.icons.outlined.Image
import androidx.compose.material.icons.outlined.UploadFile
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.DocumentTypes
import com.dwar.app.core.network.ResidentDocument

/** Profile photo and resident documents, shown on the resident's home screen. */
@Composable
fun MyFilesCard(name: String, snackbar: SnackbarHostState, viewModel: MyFilesViewModel = hiltViewModel()) {
    val state by viewModel.state.collectAsStateWithLifecycle()
    val context = LocalContext.current
    var removing by remember { mutableStateOf<ResidentDocument?>(null) }
    val pickDocument = rememberLauncherForActivityResult(ActivityResultContracts.OpenDocument()) { uri -> uri?.let(viewModel::onDocument) }

    LaunchedEffect(state.notice) {
        state.notice?.let {
            snackbar.showSnackbar(tr(it))
            viewModel.onNoticeShown()
        }
    }

    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
            Text(tr("Profile photo"), style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
            PhotoPicker(
                currentUrl = state.photoUrl,
                name = name,
                localUri = null,
                uploading = state.photoUploading,
                onPicked = viewModel::onPhoto,
                onRemove = viewModel::removePhoto,
            )
            if (state.canAddDocuments) {
                HorizontalDivider()
                Text(tr("My documents"), style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                Text(
                    tr("ID proof, address proof and agreements for your society office. Images or PDF, up to 10 MB."),
                    style = MaterialTheme.typography.bodySmall,
                )
                if (state.documents.isEmpty() && !state.isLoading) {
                    Text(tr("No documents uploaded yet."), style = MaterialTheme.typography.bodyMedium)
                }
                state.documents.forEach { doc ->
                    Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                        Icon(
                            if (doc.contentType == "application/pdf") Icons.Outlined.Description else Icons.Outlined.Image,
                            contentDescription = null,
                            tint = MaterialTheme.colorScheme.primary,
                        )
                        Column(Modifier.weight(1f)) {
                            Text(doc.fileName, maxLines = 1, overflow = TextOverflow.Ellipsis, fontWeight = FontWeight.Medium)
                            Text(tr(DocumentTypes.label(doc.documentType)), style = MaterialTheme.typography.bodySmall)
                        }
                        TextButton(onClick = { openFile(context, doc.url) }) { Text(tr("View")) }
                        TextButton(onClick = { removing = doc }) { Text(tr("Remove")) }
                    }
                }
                Row(Modifier.horizontalScroll(rememberScrollState()), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    DocumentTypes.all.forEach { type ->
                        FilterChip(
                            selected = state.documentType == type,
                            onClick = { viewModel.onDocumentType(type) },
                            label = { Text(tr(DocumentTypes.label(type))) },
                        )
                    }
                }
                Button(
                    enabled = !state.documentUploading,
                    onClick = { pickDocument.launch(arrayOf("image/jpeg", "image/png", "image/webp", "application/pdf")) },
                ) {
                    if (state.documentUploading) {
                        CircularProgressIndicator(Modifier.size(18.dp), strokeWidth = 2.dp)
                    } else {
                        Icon(Icons.Outlined.UploadFile, contentDescription = null)
                    }
                    Text(" " + tr("Upload document"))
                }
            }
        }
    }

    removing?.let { doc ->
        AlertDialog(
            onDismissRequest = { removing = null },
            title = { Text(tr("Remove document?")) },
            text = { Text(tr("{{name}} will be removed from your profile.", "name" to doc.fileName)) },
            confirmButton = {
                TextButton(onClick = {
                    viewModel.removeDocument(doc)
                    removing = null
                }) { Text(tr("Remove")) }
            },
            dismissButton = { TextButton(onClick = { removing = null }) { Text(tr("Cancel")) } },
        )
    }
}
