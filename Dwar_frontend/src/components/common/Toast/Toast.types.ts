export type ToastVariant = 'success' | 'error' | 'warning' | 'info'

export interface ToastOptions {
  message: string
  variant?: ToastVariant
  duration?: number
}

export interface ToastItem extends Required<ToastOptions> {
  id: string
}

export interface ToastApi {
  showToast: (options: ToastOptions) => string
  showSuccess: (message: string, duration?: number) => string
  showError: (message: string, duration?: number) => string
  showWarning: (message: string, duration?: number) => string
  showInfo: (message: string, duration?: number) => string
  dismissToast: (id: string) => void
}
