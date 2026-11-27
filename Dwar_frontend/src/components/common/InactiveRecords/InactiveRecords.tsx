import { t } from '../../../i18n'
/** "Show inactive" checkbox shown next to a list's search box. */
export function ShowInactiveToggle({ checked, onChange }: { checked: boolean; onChange: (checked: boolean) => void }) {
  return (
    <label className="flex shrink-0 items-center gap-2 whitespace-nowrap text-sm text-slate-600">
      <input type="checkbox" checked={checked} onChange={(event) => onChange(event.target.checked)} />
      {t('Show inactive')}
    </label>
  )
}

export function StatusBadge({ active }: { active: boolean }) {
  return (
    <span
      className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ring-1 ring-inset ${active ? 'bg-emerald-50 text-emerald-700 ring-emerald-600/20' : 'bg-slate-100 text-slate-600 ring-slate-500/20'}`}
    >
      {active ? t('Active') : t('Inactive')}
    </span>
  )
}

const approvalStyles: Record<string, [string, string]> = {
  APPROVED: ['Approved', 'bg-emerald-50 text-emerald-700 ring-emerald-600/20'],
  PENDING: ['Pending', 'bg-amber-50 text-amber-700 ring-amber-600/20'],
  REJECTED: ['Rejected', 'bg-rose-50 text-rose-700 ring-rose-600/20'],
  INACTIVE: ['Inactive', 'bg-slate-100 text-slate-600 ring-slate-500/20'],
}

/** Resident approval status as a coloured pill (Approved / Pending / Rejected / Inactive). */
export function ApprovalBadge({ status }: { status: string | null | undefined }) {
  const [label, style] = approvalStyles[status ?? ''] ?? [status ?? '—', 'bg-slate-100 text-slate-600 ring-slate-500/20']
  return (
    <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ring-1 ring-inset ${style}`}>{t(label)}</span>
  )
}
