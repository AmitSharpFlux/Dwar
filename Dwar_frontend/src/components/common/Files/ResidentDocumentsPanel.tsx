import { useRef, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  documentAccept,
  documentTypeLabels,
  documentTypes,
  filesApi,
  fileUrl,
  formatBytes,
  maxUploadBytes,
  type DocumentType,
} from '../../../api/files'
import { getApiErrorMessage } from '../../../api/apiClient'
import { useToast } from '../Toast/useToast'
import { useConfirm } from '../ConfirmDialog/useConfirm'
import { ui } from '../../../design-system/tokens'
import { currentLocale, t } from '../../../i18n'
import { PhotoThumb } from './PhotoField'

interface Props {
  residentId: string
  organizationId: string
  communityId: string
  name: string
  canEdit: boolean
}

/** A resident's profile photo and documents (ID proof, agreement…), for admins reviewing or updating a resident. */
export function ResidentDocumentsPanel({ residentId, organizationId, communityId, name, canEdit }: Props) {
  const key = ['resident-files', residentId, organizationId, communityId]
  const queryClient = useQueryClient()
  const { showError, showSuccess } = useToast()
  const confirm = useConfirm()
  const input = useRef<HTMLInputElement>(null)
  const [documentType, setDocumentType] = useState<DocumentType>('ID_PROOF')
  const files = useQuery({ queryKey: key, queryFn: () => filesApi.residentFiles(residentId, organizationId, communityId) })

  const add = useMutation({
    mutationFn: async (file: File) => {
      const uploaded = await filesApi.upload(file, 'RESIDENT_DOCUMENT')
      return filesApi.addResidentDocument(residentId, organizationId, communityId, uploaded.id, documentType)
    },
    onSuccess: (data) => {
      queryClient.setQueryData(key, data)
      showSuccess(t('Document added.'))
    },
    onError: (error) => showError(t(getApiErrorMessage(error, 'The document could not be uploaded.'))),
    onSettled: () => {
      if (input.current) input.current.value = ''
    },
  })
  const remove = useMutation({
    mutationFn: (documentId: string) => filesApi.removeResidentDocument(residentId, organizationId, communityId, documentId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: key })
      showSuccess(t('Document removed.'))
    },
    onError: (error) => showError(t(getApiErrorMessage(error))),
  })

  function pick(file: File | undefined) {
    if (!file) return
    if (file.size > maxUploadBytes) return showError(t('The file is too large. The limit is 10 MB.'))
    add.mutate(file)
  }

  return (
    <section className={`${ui.panel} p-6`}>
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-4">
          <PhotoThumb url={files.data?.photoUrl} name={name} size="lg" />
          <div>
            <h2 className="text-lg font-semibold">{t('Photo and documents')}</h2>
            <p className="text-sm text-slate-600">{t('ID proof, address proof and agreements shared by the resident.')}</p>
          </div>
        </div>
        {canEdit && (
          <div className="flex flex-wrap items-center gap-2">
            <select
              className={`${ui.select} w-auto`}
              value={documentType}
              aria-label={t('Document type')}
              onChange={(e) => setDocumentType(e.target.value as DocumentType)}
            >
              {documentTypes.map((type) => (
                <option key={type} value={type}>
                  {t(documentTypeLabels[type])}
                </option>
              ))}
            </select>
            <input ref={input} type="file" accept={documentAccept} className="hidden" onChange={(e) => pick(e.target.files?.[0])} />
            <button type="button" className={ui.primaryButton} disabled={add.isPending} onClick={() => input.current?.click()}>
              {add.isPending ? t('Uploading…') : t('Upload document')}
            </button>
          </div>
        )}
      </div>
      <div className="mt-5">
        {files.isLoading ? (
          <p className="text-sm text-slate-500">{t('Loading…')}</p>
        ) : files.isError ? (
          <p className="text-sm text-rose-700">{t(getApiErrorMessage(files.error))}</p>
        ) : !files.data?.documents.length ? (
          <p className="rounded-lg border border-dashed border-slate-300 p-4 text-center text-sm text-slate-500">
            {t('No documents uploaded yet.')}
          </p>
        ) : (
          <ul className="divide-y divide-slate-100 rounded-lg border border-slate-200">
            {files.data.documents.map((doc) => (
              <li key={doc.id} className="flex flex-wrap items-center justify-between gap-3 p-3">
                <div className="flex min-w-0 items-center gap-3">
                  <span
                    className={`grid h-10 w-10 shrink-0 place-items-center rounded-lg text-xs font-bold ${
                      doc.contentType === 'application/pdf' ? 'bg-rose-50 text-rose-700' : 'bg-sky-50 text-sky-700'
                    }`}
                  >
                    {doc.contentType === 'application/pdf' ? 'PDF' : 'IMG'}
                  </span>
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium">{doc.fileName}</p>
                    <p className="text-xs text-slate-500">
                      {t(documentTypeLabels[doc.documentType] ?? 'Other document')} · {formatBytes(doc.sizeBytes)} ·{' '}
                      {new Date(doc.uploadedAt).toLocaleDateString(currentLocale())}
                    </p>
                  </div>
                </div>
                <div className="flex gap-2">
                  <a className={ui.secondaryButton} href={fileUrl(doc.url)} target="_blank" rel="noreferrer">
                    {t('View')}
                  </a>
                  {canEdit && (
                    <button
                      type="button"
                      className={ui.ghostButton}
                      disabled={remove.isPending}
                      onClick={async () => {
                        if (
                          await confirm({
                            title: t('Remove document?'),
                            message: t('{{name}} will be removed from this resident.', { name: doc.fileName }),
                            confirmLabel: t('Remove'),
                            variant: 'danger',
                          })
                        )
                          remove.mutate(doc.id)
                      }}
                    >
                      {t('Remove')}
                    </button>
                  )}
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>
    </section>
  )
}
