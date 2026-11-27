import { useEffect, type ReactNode } from 'react'

export type AlertVariant = 'success' | 'error' | 'warning' | 'info' | 'question'

const iconStyles: Record<AlertVariant, string> = {
  success: 'border-emerald-300 text-emerald-500',
  error: 'border-rose-300 text-rose-500',
  warning: 'border-orange-300 text-orange-400',
  question: 'border-orange-300 text-orange-400',
  info: 'border-sky-300 text-sky-500',
}

/** Large outlined circle icon (✓, ✕, !, i), animated in, in the style of a classic alert dialog. */
export function AlertIcon({ variant }: { variant: AlertVariant }) {
  return (
    <div className={`alert-icon mx-auto grid h-24 w-24 place-items-center rounded-full border-4 ${iconStyles[variant]}`} aria-hidden="true">
      <svg
        viewBox="0 0 48 48"
        className="h-12 w-12"
        fill="none"
        stroke="currentColor"
        strokeWidth="4"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        {variant === 'success' && <path className="alert-icon-draw" d="M12 25l8 8 16-18" />}
        {variant === 'error' && <path className="alert-icon-draw" d="M15 15l18 18M33 15L15 33" />}
        {(variant === 'warning' || variant === 'question') && (
          <>
            <path className="alert-icon-draw" d="M24 10v18" />
            <circle cx="24" cy="37" r="1.5" fill="currentColor" />
          </>
        )}
        {variant === 'info' && (
          <>
            <circle cx="24" cy="12" r="1.5" fill="currentColor" />
            <path className="alert-icon-draw" d="M24 21v17" />
          </>
        )}
      </svg>
    </div>
  )
}

interface AlertPopupProps {
  variant: AlertVariant
  title: string
  message?: ReactNode
  /** Buttons, rendered centred below the message. */
  actions: ReactNode
  /** Called for Escape and clicks on the backdrop. */
  onDismiss: () => void
  role?: 'dialog' | 'alertdialog'
  /** Optional progress bar (auto-closing messages), in milliseconds. */
  timer?: number
  zIndex?: string
}

/** Centred modal popup: dimmed backdrop, white card, round icon, title, message and actions. */
export function AlertPopup({ variant, title, message, actions, onDismiss, role = 'dialog', timer, zIndex = 'z-[110]' }: AlertPopupProps) {
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onDismiss()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onDismiss])

  return (
    <div
      className={`alert-backdrop fixed inset-0 ${zIndex} grid place-items-center bg-slate-900/50 p-4`}
      role="presentation"
      onMouseDown={onDismiss}
    >
      <section
        role={role}
        aria-modal="true"
        aria-labelledby="alert-popup-title"
        aria-describedby={message ? 'alert-popup-message' : undefined}
        onMouseDown={(event) => event.stopPropagation()}
        className="alert-card relative w-full max-w-md overflow-hidden rounded-xl bg-white px-6 pt-8 pb-7 text-center shadow-2xl sm:px-10"
      >
        <AlertIcon variant={variant} />
        <h2 id="alert-popup-title" className="mt-6 text-2xl font-semibold text-slate-800">
          {title}
        </h2>
        {message && (
          <p id="alert-popup-message" className="mt-3 text-base leading-7 text-slate-600">
            {message}
          </p>
        )}
        <div className="mt-7 flex flex-wrap justify-center gap-3">{actions}</div>
        {timer ? (
          <div className="alert-timer absolute inset-x-0 bottom-0 h-1 bg-slate-200" style={{ animationDuration: `${timer}ms` }} />
        ) : null}
      </section>
    </div>
  )
}
