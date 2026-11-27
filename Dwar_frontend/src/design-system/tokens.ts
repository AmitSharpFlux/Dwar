/**
 * Shared class names. Buttons carry `btn` / `btn-<variant>` marker classes so tables can render them compactly
 * (see index.css: `td .btn`). Links that look like buttons use the same tokens.
 */
const buttonBase =
  'btn inline-flex h-10 items-center justify-center gap-2 whitespace-nowrap rounded-lg px-4 text-sm font-medium shadow-sm transition-colors ' +
  'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50 aria-disabled:pointer-events-none aria-disabled:opacity-50'

const field =
  'w-full rounded-lg border border-slate-300 bg-white text-sm text-slate-900 shadow-sm transition-colors placeholder:text-slate-400 ' +
  'hover:border-slate-400 focus:border-indigo-500 focus:outline-none focus:ring-4 focus:ring-indigo-500/15 ' +
  'disabled:cursor-not-allowed disabled:border-slate-200 disabled:bg-slate-50 disabled:text-slate-500 ' +
  'user-invalid:border-rose-400 user-invalid:focus:ring-rose-500/15'

export const ui = {
  page: 'min-h-screen bg-slate-50 text-slate-900',
  panel: 'rounded-xl border border-slate-200 bg-white shadow-sm',
  input: `${field} h-10 px-3`,
  textarea: `${field} min-h-24 px-3 py-2`,
  select: `${field} h-10 appearance-none bg-[length:1rem] bg-[right_0.75rem_center] bg-no-repeat pl-3 pr-9`,
  primaryButton: `${buttonBase} btn-primary bg-indigo-600 text-white hover:bg-indigo-700 active:bg-indigo-800 focus-visible:ring-indigo-500`,
  secondaryButton: `${buttonBase} btn-secondary border border-slate-300 bg-white text-slate-700 hover:bg-slate-50 hover:text-slate-900 active:bg-slate-100 focus-visible:ring-slate-400`,
  dangerButton: `${buttonBase} btn-danger bg-rose-600 text-white hover:bg-rose-700 active:bg-rose-800 focus-visible:ring-rose-500`,
  ghostButton: `${buttonBase} btn-ghost bg-transparent text-slate-600 shadow-none hover:bg-slate-100 hover:text-slate-900 focus-visible:ring-slate-400`,
} as const
