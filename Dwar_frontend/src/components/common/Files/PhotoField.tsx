import { useRef, useState } from 'react'
import { filesApi, fileUrl, imageAccept, maxUploadBytes, type FilePurpose } from '../../../api/files'
import { getApiErrorMessage } from '../../../api/apiClient'
import { useToast } from '../Toast/useToast'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

/** Round photo with initials when there is no photo. */
export function PhotoThumb({ url, name, size = 'md' }: { url?: string | null; name?: string; size?: 'sm' | 'md' | 'lg' }) {
  const box = size === 'sm' ? 'h-9 w-9 text-sm' : size === 'lg' ? 'h-20 w-20 text-2xl' : 'h-12 w-12 text-base'
  const src = fileUrl(url)
  const [broken, setBroken] = useState(false)
  if (src && !broken)
    return (
      <a href={src} target="_blank" rel="noreferrer" className="shrink-0" title={t('Open photo')}>
        <img
          src={src}
          alt={name ?? ''}
          onError={() => setBroken(true)}
          className={`${box} rounded-full border border-slate-200 object-cover`}
        />
      </a>
    )
  return (
    <div className={`${box} grid shrink-0 place-items-center rounded-full bg-indigo-100 font-bold text-indigo-700`} aria-hidden="true">
      {(name?.trim().charAt(0) || '?').toUpperCase()}
    </div>
  )
}

interface PhotoFieldProps {
  purpose: FilePurpose
  /** Photo already saved on the record. */
  currentUrl?: string | null
  name?: string
  /** Called with the new upload id, or null when the photo is removed. */
  onChange: (fileId: string | null) => void
  /** Lets phones and tablets open the camera directly (gate desk). */
  camera?: boolean
}

/** Pick (or take) a photo: it is uploaded right away and the form sends the returned id when saved. */
export function PhotoField({ purpose, currentUrl, name, onChange, camera }: PhotoFieldProps) {
  const input = useRef<HTMLInputElement>(null)
  const { showError } = useToast()
  const [preview, setPreview] = useState<string | null | undefined>(undefined)
  const [uploading, setUploading] = useState(false)
  const shown = preview === undefined ? currentUrl : preview

  async function choose(file: File | undefined) {
    if (!file) return
    if (!file.type.startsWith('image/')) return showError(t('Upload a JPG, PNG or WebP image.'))
    if (file.size > maxUploadBytes * 3) return showError(t('The file is too large. The limit is 10 MB.'))
    setUploading(true)
    try {
      const uploaded = await filesApi.upload(file, purpose)
      setPreview(uploaded.url)
      onChange(uploaded.id)
    } catch (error) {
      showError(t(getApiErrorMessage(error, 'The photo could not be uploaded.')))
    } finally {
      setUploading(false)
      if (input.current) input.current.value = ''
    }
  }

  return (
    <div className="flex items-center gap-4">
      <PhotoThumb url={shown} name={name} size="lg" />
      <div className="flex flex-wrap gap-2">
        <input
          ref={input}
          type="file"
          accept={imageAccept}
          capture={camera ? 'environment' : undefined}
          className="hidden"
          onChange={(e) => void choose(e.target.files?.[0])}
        />
        <button type="button" className={ui.secondaryButton} disabled={uploading} onClick={() => input.current?.click()}>
          {uploading ? t('Uploading…') : shown ? t('Change photo') : camera ? t('Take photo') : t('Add photo')}
        </button>
        {shown && !uploading && (
          <button
            type="button"
            className={ui.ghostButton}
            onClick={() => {
              setPreview(null)
              onChange(null)
            }}
          >
            {t('Remove photo')}
          </button>
        )}
      </div>
    </div>
  )
}
