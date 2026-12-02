package com.dwar.app.core.network

// Uploads (POST api/resident/files) and the records that use them. File links ("url", "photoUrl") are signed paths on
// the gateway that work without the sign-in token; see FileLinks.absolute.

data class UploadedFile(
    val id: String,
    val purpose: String,
    val fileName: String,
    val contentType: String,
    val sizeBytes: Long,
    val url: String,
)

data class ResidentDocument(
    val id: String,
    val documentType: String,
    val fileName: String,
    val contentType: String,
    val sizeBytes: Long,
    val uploadedAt: String,
    val url: String,
)

data class ResidentFiles(val photoUrl: String?, val documents: List<ResidentDocument>)

data class PhotoUrl(val photoUrl: String?)

data class PhotoRequest(val fileId: String)

data class DocumentRequest(val fileId: String, val documentType: String)

data class ForgotPasswordRequest(val email: String, val language: String)

object FilePurposes {
    const val VISITOR_PHOTO = "VISITOR_PHOTO"
    const val DAILY_HELP_PHOTO = "DAILY_HELP_PHOTO"
    const val PROFILE_PHOTO = "PROFILE_PHOTO"
    const val RESIDENT_DOCUMENT = "RESIDENT_DOCUMENT"
    const val HELPDESK_ATTACHMENT = "HELPDESK_ATTACHMENT"
}

object DocumentTypes {
    val all = listOf("ID_PROOF", "ADDRESS_PROOF", "AGREEMENT", "OTHER")

    /** English labels, translated with AppText. */
    fun label(type: String) = when (type) {
        "ID_PROOF" -> "ID proof"
        "ADDRESS_PROOF" -> "Address proof"
        "AGREEMENT" -> "Rent / sale agreement"
        else -> "Other document"
    }
}

object FileLinks {
    /** Signed paths from the API ("/api/resident/files/…") are on the gateway; absolute links (S3 later) are kept. */
    fun absolute(url: String?, gatewayBaseUrl: String): String? = when {
        url.isNullOrBlank() -> null
        url.startsWith("http://") || url.startsWith("https://") -> url
        else -> gatewayBaseUrl.trimEnd('/') + "/" + url.trimStart('/')
    }
}
