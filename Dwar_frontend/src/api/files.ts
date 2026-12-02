import { residentApiClient } from './apiClient'

export type FilePurpose = 'VISITOR_PHOTO' | 'DAILY_HELP_PHOTO' | 'PROFILE_PHOTO' | 'RESIDENT_DOCUMENT' | 'HELPDESK_ATTACHMENT'
export const documentTypes = ['ID_PROOF', 'ADDRESS_PROOF', 'AGREEMENT', 'OTHER'] as const
export type DocumentType = (typeof documentTypes)[number]

/** English labels (translated with t()). */
export const documentTypeLabels: Record<DocumentType, string> = {
  ID_PROOF: 'ID proof',
  ADDRESS_PROOF: 'Address proof',
  AGREEMENT: 'Rent / sale agreement',
  OTHER: 'Other document',
}

export interface UploadedFile {
  id: string
  purpose: FilePurpose
  fileName: string
  contentType: string
  sizeBytes: number
  url: string
}

export interface ResidentDocument {
  id: string
  documentType: DocumentType
  fileName: string
  contentType: string
  sizeBytes: number
  uploadedAt: string
  url: string
}

export interface ResidentFiles {
  photoUrl: string | null
  documents: ResidentDocument[]
}

export const maxUploadBytes = 10 * 1024 * 1024
export const imageAccept = 'image/jpeg,image/png,image/webp'
export const documentAccept = `${imageAccept},application/pdf`

/**
 * File links from the API are signed paths ("/api/resident/files/…"); they work in <img> and <a> without the
 * sign-in token. Paths are on the API gateway; absolute links (S3 later) are used as they are.
 */
export function fileUrl(url: string | null | undefined): string | undefined {
  if (!url) return undefined
  if (/^https?:\/\//i.test(url)) return url
  return (import.meta.env.VITE_API_BASE_URL ?? '').replace(/\/$/, '') + url
}

/** Photos are shrunk in the browser (longest side 1600 px, JPEG) so uploads are fast and small. */
export async function shrinkImage(file: File, maxSide = 1600, quality = 0.85): Promise<Blob> {
  if (!file.type.startsWith('image/') || typeof createImageBitmap !== 'function') return file
  try {
    const bitmap = await createImageBitmap(file)
    const scale = Math.min(1, maxSide / Math.max(bitmap.width, bitmap.height))
    if (scale === 1 && file.size < 1024 * 1024) return file
    const canvas = document.createElement('canvas')
    canvas.width = Math.round(bitmap.width * scale)
    canvas.height = Math.round(bitmap.height * scale)
    canvas.getContext('2d')?.drawImage(bitmap, 0, 0, canvas.width, canvas.height)
    bitmap.close()
    const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/jpeg', quality))
    return blob && blob.size < file.size ? blob : file
  } catch {
    return file
  }
}

export const filesApi = {
  upload: async (file: File, purpose: FilePurpose) => {
    const body = file.type === 'application/pdf' ? file : await shrinkImage(file)
    const form = new FormData()
    const name = body === file ? file.name : file.name.replace(/\.[^.]+$/, '') + '.jpg'
    form.append('file', body, name)
    form.append('purpose', purpose)
    return residentApiClient.post<never, UploadedFile>('/api/resident/files', form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    })
  },
  myPhoto: () => residentApiClient.get<never, { photoUrl: string | null }>('/api/resident/me/photo'),
  setMyPhoto: (fileId: string) => residentApiClient.put<never, { photoUrl: string | null }>('/api/resident/me/photo', { fileId }),
  removeMyPhoto: () => residentApiClient.delete<never, { photoUrl: null }>('/api/resident/me/photo'),
  residentFiles: (residentId: string, organizationId: string, communityId: string) =>
    residentApiClient.get<never, ResidentFiles>(`/api/resident/residents/${residentId}/documents`, {
      params: { organizationId, communityId },
    }),
  addResidentDocument: (residentId: string, organizationId: string, communityId: string, fileId: string, documentType: DocumentType) =>
    residentApiClient.post<never, ResidentFiles>(
      `/api/resident/residents/${residentId}/documents`,
      { fileId, documentType },
      { params: { organizationId, communityId } },
    ),
  removeResidentDocument: (residentId: string, organizationId: string, communityId: string, documentId: string) =>
    residentApiClient.delete<never, { id: string }>(`/api/resident/residents/${residentId}/documents/${documentId}`, {
      params: { organizationId, communityId },
    }),
}

export function formatBytes(bytes: number) {
  return bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}
