export interface ConfirmOptions {
  title: string
  message: string
  confirmLabel?: string
  cancelLabel?: string
  variant?: 'default' | 'danger'
}

export type ConfirmFunction = (options: ConfirmOptions) => Promise<boolean>
