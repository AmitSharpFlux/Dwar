package com.dwar.app.feature.files

import android.content.Context
import android.graphics.Bitmap
import android.graphics.BitmapFactory
import android.graphics.Matrix
import android.net.Uri
import android.provider.OpenableColumns
import androidx.exifinterface.media.ExifInterface
import com.dwar.app.core.network.ApiCallExecutor
import com.dwar.app.core.network.ApiFailure
import com.dwar.app.core.network.DocumentRequest
import com.dwar.app.core.network.DwarApi
import com.dwar.app.core.network.PhotoRequest
import com.dwar.app.core.network.ResidentFiles
import com.dwar.app.core.network.UploadedFile
import com.dwar.app.core.network.resultOf
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.MultipartBody
import okhttp3.RequestBody.Companion.toRequestBody
import java.io.ByteArrayOutputStream
import javax.inject.Inject
import kotlin.math.max

/** Photos and documents: upload first, then attach the returned id (walk-in, daily help, profile, documents). */
interface FilesRepository {
    /** Uploads a picked/taken photo (shrunk to 1600 px JPEG) or a PDF (documents only). */
    suspend fun upload(uri: Uri, purpose: String): Result<UploadedFile>
    suspend fun myPhoto(): Result<String?>

    /** Sets the profile photo to an uploaded file, or removes it when [fileId] is null. Returns the new link. */
    suspend fun setMyPhoto(fileId: String?): Result<String?>
    suspend fun myDocuments(): Result<ResidentFiles>
    suspend fun addDocument(fileId: String, documentType: String): Result<ResidentFiles>
    suspend fun removeDocument(documentId: String): Result<Unit>
}

/** Default for screens built without uploads (tests): every call fails politely. */
object NoFiles : FilesRepository {
    private fun <T> off(): Result<T> = Result.failure(ApiFailure.Rejected("Uploads are not available."))
    override suspend fun upload(uri: Uri, purpose: String): Result<UploadedFile> = off()
    override suspend fun myPhoto(): Result<String?> = off()
    override suspend fun setMyPhoto(fileId: String?): Result<String?> = off()
    override suspend fun myDocuments(): Result<ResidentFiles> = off()
    override suspend fun addDocument(fileId: String, documentType: String): Result<ResidentFiles> = off()
    override suspend fun removeDocument(documentId: String): Result<Unit> = off()
}

class FilesRepositoryImpl @Inject constructor(
    @ApplicationContext private val context: Context,
    private val api: DwarApi,
    private val executor: ApiCallExecutor,
) : FilesRepository {
    private suspend fun <T> call(block: suspend () -> com.dwar.app.core.network.ApiResponse<T>): Result<T> = resultOf { executor.execute(block) }

    override suspend fun upload(uri: Uri, purpose: String): Result<UploadedFile> = resultOf {
        val (bytes, name, type) = withContext(Dispatchers.IO) { read(uri) }
        if (bytes.size > MAX_BYTES) throw ApiFailure.Rejected("The file is too large. The limit is 10 MB.")
        val part = MultipartBody.Part.createFormData("file", name, bytes.toRequestBody(type.toMediaType()))
        executor.execute { api.upload(part, purpose.toRequestBody("text/plain".toMediaType())) }
    }

    override suspend fun myPhoto() = call { api.myPhoto() }.map { it.photoUrl }

    override suspend fun setMyPhoto(fileId: String?) =
        (if (fileId == null) call { api.removeMyPhoto() } else call { api.setMyPhoto(PhotoRequest(fileId)) }).map { it.photoUrl }

    override suspend fun myDocuments() = call { api.myDocuments() }

    override suspend fun addDocument(fileId: String, documentType: String) = call { api.addMyDocument(DocumentRequest(fileId, documentType)) }

    override suspend fun removeDocument(documentId: String) = call { api.removeMyDocument(documentId) }.map { }

    /** PDFs are sent as they are; images are turned upright and shrunk so uploads are quick on mobile data. */
    private fun read(uri: Uri): Triple<ByteArray, String, String> {
        val resolver = context.contentResolver
        val type = resolver.getType(uri) ?: "image/jpeg"
        val name = resolver.query(uri, arrayOf(OpenableColumns.DISPLAY_NAME), null, null, null)?.use { c ->
            if (c.moveToFirst()) c.getString(0) else null
        } ?: "photo.jpg"
        val raw = resolver.openInputStream(uri)?.use { it.readBytes() } ?: throw ApiFailure.Rejected("The file could not be read.")
        if (type == "application/pdf") return Triple(raw, name, type)
        return Triple(shrink(raw), name.substringBeforeLast('.') + ".jpg", "image/jpeg")
    }

    private fun shrink(raw: ByteArray): ByteArray {
        val bounds = BitmapFactory.Options().apply { inJustDecodeBounds = true }
        BitmapFactory.decodeByteArray(raw, 0, raw.size, bounds)
        if (bounds.outWidth <= 0) throw ApiFailure.Rejected("Upload a JPG, PNG or WebP image.")
        var sample = 1
        while (max(bounds.outWidth, bounds.outHeight) / (sample * 2) >= MAX_SIDE) sample *= 2
        var bitmap = BitmapFactory.decodeByteArray(raw, 0, raw.size, BitmapFactory.Options().apply { inSampleSize = sample })
            ?: throw ApiFailure.Rejected("Upload a JPG, PNG or WebP image.")
        val scale = MAX_SIDE.toFloat() / max(bitmap.width, bitmap.height)
        val matrix = Matrix()
        if (scale < 1f) matrix.postScale(scale, scale)
        val rotation = runCatching { ExifInterface(raw.inputStream()).rotationDegrees }.getOrDefault(0)
        if (rotation != 0) matrix.postRotate(rotation.toFloat())
        if (!matrix.isIdentity) bitmap = Bitmap.createBitmap(bitmap, 0, 0, bitmap.width, bitmap.height, matrix, true)
        return ByteArrayOutputStream().use { out ->
            bitmap.compress(Bitmap.CompressFormat.JPEG, QUALITY, out)
            out.toByteArray()
        }
    }

    private companion object {
        const val MAX_SIDE = 1600
        const val QUALITY = 85
        const val MAX_BYTES = 10 * 1024 * 1024
    }
}
