import type { ToastOptions } from './Toast.types'

/**
 * App-wide popup channel usable outside React components (React Query global handlers, the API client,
 * auth flows). ToastProvider subscribes and renders the popups.
 */
type Listener = (options: ToastOptions) => void
const listeners = new Set<Listener>()
const FLASH_KEY = 'dwar.flash'

export const toastBus = {
  subscribe(listener: Listener) {
    listeners.add(listener)
    return () => listeners.delete(listener)
  },
  show(options: ToastOptions) {
    listeners.forEach((listener) => listener(options))
  },
  success: (message: string) => toastBus.show({ message, variant: 'success' }),
  error: (message: string) => toastBus.show({ message, variant: 'error' }),
  info: (message: string) => toastBus.show({ message, variant: 'info' }),
  /** Shows a popup after the next full page load (e.g. "Signed out" before redirecting to /login). */
  flash(options: ToastOptions) {
    try {
      sessionStorage.setItem(FLASH_KEY, JSON.stringify(options))
    } catch {
      /* storage unavailable: the popup is skipped */
    }
  },
  takeFlash(): ToastOptions | null {
    try {
      const raw = sessionStorage.getItem(FLASH_KEY)
      sessionStorage.removeItem(FLASH_KEY)
      return raw ? (JSON.parse(raw) as ToastOptions) : null
    } catch {
      return null
    }
  },
}
