import { useCallback, useRef, useState, type ReactNode } from 'react'
import { ConfirmContext } from './ConfirmContext'
import type { ConfirmFunction, ConfirmOptions } from './ConfirmDialog.types'
import { AlertPopup } from '../Feedback/AlertPopup'
import { popupButton } from '../Feedback/popupButtons'
import { t } from '../../../i18n'

/** Confirmation popup: orange "!" icon, large title, message, Confirm (green, or red for destructive actions) and Cancel. */
export function ConfirmDialogProvider({ children }: { children: ReactNode }) {
  const [options, setOptions] = useState<ConfirmOptions | null>(null)
  const resolver = useRef<((result: boolean) => void) | null>(null)
  const confirm = useCallback<ConfirmFunction>(
    (nextOptions) =>
      new Promise<boolean>((resolve) => {
        resolver.current?.(false)
        resolver.current = resolve
        setOptions(nextOptions)
      }),
    [],
  )
  const close = useCallback((result: boolean) => {
    resolver.current?.(result)
    resolver.current = null
    setOptions(null)
  }, [])
  const cancel = useCallback(() => close(false), [close])

  return (
    <ConfirmContext.Provider value={confirm}>
      {children}
      {options && (
        <AlertPopup
          role="alertdialog"
          variant="warning"
          title={t(options.title)}
          message={t(options.message)}
          onDismiss={cancel}
          actions={
            <>
              <button
                type="button"
                autoFocus={options.variant !== 'danger'}
                className={options.variant === 'danger' ? popupButton.danger : popupButton.confirm}
                onClick={() => close(true)}
              >
                {t(options.confirmLabel ?? 'Confirm')}
              </button>
              <button type="button" autoFocus={options.variant === 'danger'} className={popupButton.cancel} onClick={cancel}>
                {t(options.cancelLabel ?? 'Cancel')}
              </button>
            </>
          }
        />
      )}
    </ConfirmContext.Provider>
  )
}
