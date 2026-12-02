import { useRef, useState } from 'react'
import { documentAccept, filesApi, fileUrl, formatBytes, maxUploadBytes, type UploadedFile } from '../../../api/files'
import { getApiErrorMessage } from '../../../api/apiClient'
import { useToast } from '../../../components/common/Toast/useToast'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'
import type { Attachment } from '../api/helpdeskApi'

const MAX_ATTACHMENTS = 5

/** Photos or PDFs added to a ticket or reply: uploaded right away, the ids are sent with the form. */
export function AttachmentPicker({ files, onChange }: { files: UploadedFile[]; onChange: (files: UploadedFile[]) => void }) {
  const input = useRef<HTMLInputElement>(null)
  const { showError } = useToast()
  const [uploading, setUploading] = useState(0)

  async function pick(list: FileList | null) {
    if (!list) return
    const chosen = [...list].slice(0, MAX_ATTACHMENTS - files.length)
    if (list.length > chosen.length) showError(t('Attach at most {{count}} files.', { count: MAX_ATTACHMENTS }))
    setUploading((n) => n + chosen.length)
    const added: UploadedFile[] = []
    for (const file of chosen) {
      try {
        if (file.size > maxUploadBytes * 3) throw new Error('The file is too large. The limit is 10 MB.')
        added.push(await filesApi.upload(file, 'HELPDESK_ATTACHMENT'))
      } catch (error) {
        showError(`${file.name}: ${t(getApiErrorMessage(error, 'The file could not be uploaded.'))}`)
      } finally {
        setUploading((n) => n - 1)
      }
    }
    onChange([...files, ...added])
    if (input.current) input.current.value = ''
  }

  return (
    <div className="flex flex-wrap items-center gap-2">
      {files.map((f) => (
        <span key={f.id} className="inline-flex items-center gap-1 rounded-full bg-slate-100 px-3 py-1 text-xs text-slate-700">
          {f.fileName}
          <button
            type="button"
            className="ml-1 text-slate-400 hover:text-rose-600"
            aria-label={t('Remove {{name}}', { name: f.fileName })}
            onClick={() => onChange(files.filter((x) => x.id !== f.id))}
          >
            ×
          </button>
        </span>
      ))}
      <input ref={input} type="file" multiple accept={documentAccept} className="hidden" onChange={(e) => void pick(e.target.files)} />
      {files.length < MAX_ATTACHMENTS && (
        <button type="button" className={ui.ghostButton} disabled={uploading > 0} onClick={() => input.current?.click()}>
          {uploading > 0 ? t('Uploading…') : t('Attach photo or PDF')}
        </button>
      )}
    </div>
  )
}

/** Thumbnails for images, a labelled chip for PDFs; both open the file. */
export function AttachmentList({ items }: { items: Attachment[] }) {
  if (items.length === 0) return null
  return (
    <div className="mt-2 flex flex-wrap gap-2">
      {items.map((a) => (
        <a
          key={a.id}
          href={fileUrl(a.url)}
          target="_blank"
          rel="noreferrer"
          title={`${a.fileName} · ${formatBytes(a.sizeBytes)}`}
          className="block overflow-hidden rounded-lg border border-slate-200 hover:border-indigo-400"
        >
          {a.contentType.startsWith('image/') ? (
            <img src={fileUrl(a.url)} alt={a.fileName} className="h-20 w-20 object-cover" />
          ) : (
            <span className="grid h-20 w-20 place-items-center bg-rose-50 px-1 text-center text-xs font-semibold text-rose-700">
              PDF
              <span className="block truncate text-[10px] font-normal">{a.fileName}</span>
            </span>
          )}
        </a>
      ))}
    </div>
  )
}
