import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { toastBus } from './toastBus'
import { ToastContext } from './ToastContext'
import type { ToastItem, ToastOptions, ToastVariant } from './Toast.types'
import { AlertPopup } from '../Feedback/AlertPopup'
import { popupButton } from '../Feedback/popupButtons'
import { t } from '../../../i18n'

const titles: Record<ToastVariant, string> = { success: 'Success', error: 'Error', warning: 'Warning', info: 'Information' }

/** Validation message in the app language (the browser's own validationMessage follows the OS/browser language). */
function validationText(field: HTMLInputElement): string {
  const v = field.validity
  if (v.valueMissing) return t('This field is required.')
  if (v.typeMismatch) return field.type === 'email' ? t('Enter a valid email address.') : t('Enter a valid value.')
  if (v.patternMismatch) return field.title ? t(field.title) : t('The value is not in the expected format.')
  if (v.tooShort) return t('Enter at least {{count}} characters.', { count: field.minLength })
  if (v.tooLong) return t('Enter at most {{count}} characters.', { count: field.maxLength })
  if (v.rangeUnderflow) return t('Enter a value of at least {{min}}.', { min: field.min })
  if (v.rangeOverflow) return t('Enter a value of at most {{max}}.', { max: field.max })
  if (v.stepMismatch || v.badInput) return t('Enter a valid number.')
  return field.validationMessage
}

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const dismissToast = useCallback((id: string) => setToasts((current) => current.filter((toast) => toast.id !== id)), [])
  // Identical message+variant within 2s is shown once (a page handler and a global handler may both report it).
  const recent = useRef(new Map<string, number>())
  const showToast = useCallback((options: ToastOptions) => {
    const variant = options.variant ?? 'info'
    const key = `${variant}:${options.message}`
    const now = Date.now()
    if ((recent.current.get(key) ?? 0) > now - 2000) return ''
    recent.current.set(key, now)
    const id = crypto.randomUUID()
    const toast: ToastItem = {
      id,
      message: options.message,
      variant,
      duration: options.duration ?? (variant === 'success' || variant === 'info' ? 3000 : 0),
    }
    setToasts((current) => [...current, toast])
    return id
  }, [])
  // Messages are shown one at a time as centred popups; success/info close themselves, errors/warnings wait for OK.
  const current = toasts[0]
  useEffect(() => {
    if (!current || current.duration <= 0) return
    const timer = window.setTimeout(() => dismissToast(current.id), current.duration)
    return () => window.clearTimeout(timer)
  }, [current, dismissToast])
  const dismissCurrent = useCallback(() => current && dismissToast(current.id), [current, dismissToast])
  // Popups from outside React, and a flash message carried across a full page reload.
  useEffect(() => {
    const unsubscribe = toastBus.subscribe(showToast)
    const flash = toastBus.takeFlash()
    if (flash) showToast(flash)
    return () => {
      unsubscribe()
    }
  }, [showToast])

  // Native form validation (required, min/max, type=email, pattern) as a popup instead of the browser bubble.
  useEffect(() => {
    let pending: string[] = []
    let scheduled = false
    const onInvalid = (event: Event) => {
      const field = event.target as HTMLInputElement
      const label = field.closest('label')?.childNodes[0]?.textContent?.trim() || field.getAttribute('aria-label') || field.name || 'Field'
      event.preventDefault() // no native bubble: the popup below is the message
      if (pending.length === 0) field.focus()
      pending.push(`${label}: ${validationText(field)}`)
      if (scheduled) return
      scheduled = true
      window.setTimeout(() => {
        showToast({
          message:
            pending.length === 1
              ? pending[0]
              : t('Please fix {{count}} fields — {{list}}', { count: pending.length, list: pending.join(' · ') }),
          variant: 'error',
        })
        pending = []
        scheduled = false
      }, 0)
    }
    document.addEventListener('invalid', onInvalid, true)
    return () => document.removeEventListener('invalid', onInvalid, true)
  }, [showToast])

  const value = useMemo(
    () => ({
      showToast,
      showSuccess: (message: string, duration?: number) => showToast({ message, duration, variant: 'success' }),
      showError: (message: string, duration?: number) => showToast({ message, duration, variant: 'error' }),
      showWarning: (message: string, duration?: number) => showToast({ message, duration, variant: 'warning' }),
      showInfo: (message: string, duration?: number) => showToast({ message, duration, variant: 'info' }),
      dismissToast,
    }),
    [dismissToast, showToast],
  )

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div aria-live="polite">
        {current && (
          <AlertPopup
            key={current.id}
            zIndex="z-[120]"
            role={current.variant === 'error' ? 'alertdialog' : 'dialog'}
            variant={current.variant}
            title={t(titles[current.variant])}
            message={t(current.message)}
            onDismiss={dismissCurrent}
            timer={current.duration > 0 ? current.duration : undefined}
            actions={
              <button type="button" autoFocus className={popupButton.ok} onClick={dismissCurrent}>
                {t('OK')}
              </button>
            }
          />
        )}
      </div>
    </ToastContext.Provider>
  )
}
