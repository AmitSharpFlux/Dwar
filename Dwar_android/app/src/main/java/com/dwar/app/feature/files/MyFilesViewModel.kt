package com.dwar.app.feature.files

import android.net.Uri
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dwar.app.core.network.FilePurposes
import com.dwar.app.core.network.ResidentDocument
import com.dwar.app.core.network.userMessage
import dagger.hilt.android.lifecycle.HiltViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import javax.inject.Inject

data class MyFilesUiState(
    val photoUrl: String? = null,
    val photoUploading: Boolean = false,
    val documents: List<ResidentDocument> = emptyList(),
    /** False until the user has a resident registration (documents need one). */
    val canAddDocuments: Boolean = false,
    val documentType: String = "ID_PROOF",
    val documentUploading: Boolean = false,
    val isLoading: Boolean = true,
    val notice: String? = null,
)

/** The signed-in user's profile photo and resident documents (ID proof, agreement…). */
@HiltViewModel
class MyFilesViewModel @Inject constructor(private val files: FilesRepository) : ViewModel() {
    private val mutableState = MutableStateFlow(MyFilesUiState())
    val state: StateFlow<MyFilesUiState> = mutableState.asStateFlow()

    init {
        load()
    }

    fun load() {
        viewModelScope.launch {
            val photo = files.myPhoto()
            val docs = files.myDocuments()
            mutableState.update {
                it.copy(
                    photoUrl = photo.getOrDefault(it.photoUrl),
                    documents = docs.getOrNull()?.documents ?: it.documents,
                    canAddDocuments = docs.isSuccess,
                    isLoading = false,
                )
            }
        }
    }

    fun onPhoto(uri: Uri) {
        mutableState.update { it.copy(photoUploading = true) }
        viewModelScope.launch {
            files.upload(uri, FilePurposes.PROFILE_PHOTO)
                .mapCatching { file -> files.setMyPhoto(file.id).getOrThrow() }
                .onSuccess { url -> mutableState.update { it.copy(photoUrl = url, photoUploading = false, notice = "Profile photo updated.") } }
                .onFailure { failure -> mutableState.update { it.copy(photoUploading = false, notice = failure.userMessage) } }
        }
    }

    fun removePhoto() {
        viewModelScope.launch {
            files.setMyPhoto(null)
                .onSuccess { mutableState.update { it.copy(photoUrl = null, notice = "Profile photo removed.") } }
                .onFailure { failure -> mutableState.update { it.copy(notice = failure.userMessage) } }
        }
    }

    fun onDocumentType(type: String) = mutableState.update { it.copy(documentType = type) }

    fun onDocument(uri: Uri) {
        val type = mutableState.value.documentType
        mutableState.update { it.copy(documentUploading = true) }
        viewModelScope.launch {
            files.upload(uri, FilePurposes.RESIDENT_DOCUMENT)
                .mapCatching { file -> files.addDocument(file.id, type).getOrThrow() }
                .onSuccess { result -> mutableState.update { it.copy(documents = result.documents, documentUploading = false, notice = "Document added.") } }
                .onFailure { failure -> mutableState.update { it.copy(documentUploading = false, notice = failure.userMessage) } }
        }
    }

    fun removeDocument(document: ResidentDocument) {
        viewModelScope.launch {
            files.removeDocument(document.id)
                .onSuccess {
                    mutableState.update { s -> s.copy(documents = s.documents.filter { it.id != document.id }, notice = "Document removed.") }
                }
                .onFailure { failure -> mutableState.update { it.copy(notice = failure.userMessage) } }
        }
    }

    fun onNoticeShown() = mutableState.update { it.copy(notice = null) }
}
