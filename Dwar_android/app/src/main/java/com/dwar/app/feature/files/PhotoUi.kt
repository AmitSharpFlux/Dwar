package com.dwar.app.feature.files

import android.content.ActivityNotFoundException
import android.content.Context
import android.content.Intent
import android.net.Uri
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.CameraAlt
import androidx.compose.material.icons.outlined.PhotoLibrary
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.core.content.FileProvider
import coil.compose.SubcomposeAsyncImage
import com.dwar.app.BuildConfig
import com.dwar.app.core.i18n.tr
import com.dwar.app.core.network.FileLinks
import java.io.File

/** Full link for a file path returned by the API. */
fun fileLink(url: String?): String? = FileLinks.absolute(url, BuildConfig.GATEWAY_BASE_URL)

/** Opens a document or photo in the phone's viewer / browser (signed links need no sign-in). */
fun openFile(context: Context, url: String?) {
    val link = fileLink(url) ?: return
    try {
        context.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(link)).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
    } catch (_: ActivityNotFoundException) {
        // No browser or viewer installed: nothing to open it with.
    }
}

/**
 * Round photo from a signed link (or a just-picked local [localUri]); initials while loading or when there is none.
 * Tapping a server photo opens it full size.
 */
@Composable
fun RemotePhoto(url: String?, name: String, size: Dp = 48.dp, localUri: Uri? = null) {
    val context = LocalContext.current
    val model: Any? = localUri ?: fileLink(url)
    val shape = Modifier.size(size).clip(CircleShape)
    if (model == null) {
        Initials(name, size)
        return
    }
    SubcomposeAsyncImage(
        model = model,
        contentDescription = name,
        contentScale = ContentScale.Crop,
        modifier = shape
            .border(1.dp, MaterialTheme.colorScheme.outlineVariant, CircleShape)
            .clickable(enabled = localUri == null) { openFile(context, url) },
        loading = { Initials(name, size) },
        error = { Initials(name, size) },
    )
}

@Composable
private fun Initials(name: String, size: Dp) {
    Box(
        Modifier.size(size).clip(CircleShape).background(MaterialTheme.colorScheme.primaryContainer),
        contentAlignment = Alignment.Center,
    ) {
        Text(
            name.trim().firstOrNull()?.uppercase() ?: "?",
            color = MaterialTheme.colorScheme.onPrimaryContainer,
            fontWeight = FontWeight.Bold,
            fontSize = (size.value * 0.4f).sp,
        )
    }
}

/**
 * Take a photo with the camera or choose one from the gallery. [onPicked] gets the picture; the caller uploads it.
 * Camera pictures are written to the app's cache (shared through the FileProvider), never to the gallery.
 */
@Composable
fun PhotoPicker(
    currentUrl: String?,
    name: String,
    localUri: Uri?,
    uploading: Boolean,
    onPicked: (Uri) -> Unit,
    onRemove: (() -> Unit)? = null,
    size: Dp = 80.dp,
) {
    val context = LocalContext.current
    var pendingCamera by rememberSaveable { mutableStateOf<String?>(null) }
    val camera = rememberLauncherForActivityResult(ActivityResultContracts.TakePicture()) { saved ->
        val uri = pendingCamera?.let(Uri::parse)
        pendingCamera = null
        if (saved && uri != null) onPicked(uri)
    }
    val gallery = rememberLauncherForActivityResult(ActivityResultContracts.PickVisualMedia()) { uri -> uri?.let(onPicked) }
    Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(16.dp)) {
        Box(contentAlignment = Alignment.Center) {
            RemotePhoto(currentUrl, name, size, localUri)
            if (uploading) CircularProgressIndicator(Modifier.size(size / 2))
        }
        Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedButton(
                    enabled = !uploading,
                    onClick = {
                        val uri = cameraUri(context)
                        pendingCamera = uri.toString()
                        try {
                            camera.launch(uri)
                        } catch (_: ActivityNotFoundException) {
                            pendingCamera = null
                        }
                    },
                ) {
                    Icon(Icons.Outlined.CameraAlt, contentDescription = null)
                    Text(" " + tr("Camera"))
                }
                OutlinedButton(
                    enabled = !uploading,
                    onClick = { gallery.launch(PickVisualMediaRequest(ActivityResultContracts.PickVisualMedia.ImageOnly)) },
                ) {
                    Icon(Icons.Outlined.PhotoLibrary, contentDescription = null)
                    Text(" " + tr("Gallery"))
                }
            }
            if (onRemove != null && (localUri != null || currentUrl != null) && !uploading) {
                TextButton(onClick = onRemove) { Text(tr("Remove photo")) }
            }
        }
    }
}

/** A new cache file for the camera, shared with the camera app through the FileProvider. */
internal fun cameraUri(context: Context): Uri {
    val folder = File(context.cacheDir, "camera").apply { mkdirs() }
    // Old shots are not needed once uploaded.
    folder.listFiles()?.filter { System.currentTimeMillis() - it.lastModified() > 86_400_000 }?.forEach { it.delete() }
    val file = File(folder, "photo-${System.currentTimeMillis()}.jpg")
    return FileProvider.getUriForFile(context, "${context.packageName}.files", file)
}

/** Remembers a picked photo and its upload while a form is open. */
class PhotoDraft {
    var localUri by mutableStateOf<Uri?>(null)
}

@Composable
fun rememberPhotoDraft() = remember { PhotoDraft() }
