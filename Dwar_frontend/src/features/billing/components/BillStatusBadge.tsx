import { billStatusLabel } from '../billingLabels'
import { t } from '../../../i18n'

const tones: Record<string, string> = {
  ISSUED: 'bg-sky-50 text-sky-700 ring-sky-600/20',
  PARTIALLY_PAID: 'bg-amber-50 text-amber-800 ring-amber-600/20',
  PAID: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  CANCELLED: 'bg-slate-100 text-slate-500 ring-slate-500/20',
}
const badge = 'inline-flex items-center whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset'

export function BillStatusBadge({ status, overdue }: { status: string; overdue?: boolean }) {
  return (
    <span className="inline-flex flex-wrap gap-1">
      <span className={`${badge} ${tones[status] ?? tones.CANCELLED}`}>{billStatusLabel(status)}</span>
      {overdue && <span className={`${badge} bg-rose-50 text-rose-700 ring-rose-600/20`}>{t('Overdue')}</span>}
    </span>
  )
}
