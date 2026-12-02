import { ticketStatusLabel, priorityLabel } from '../helpdeskLabels'
import { t } from '../../../i18n'

const statusTones: Record<string, string> = {
  OPEN: 'bg-sky-50 text-sky-700 ring-sky-600/20',
  IN_PROGRESS: 'bg-indigo-50 text-indigo-700 ring-indigo-600/20',
  ON_HOLD: 'bg-amber-50 text-amber-800 ring-amber-600/20',
  RESOLVED: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  CLOSED: 'bg-slate-100 text-slate-700 ring-slate-500/20',
  CANCELLED: 'bg-slate-100 text-slate-500 ring-slate-500/20',
}
const priorityTones: Record<string, string> = {
  LOW: 'bg-slate-100 text-slate-600 ring-slate-500/20',
  NORMAL: 'bg-slate-100 text-slate-700 ring-slate-500/20',
  HIGH: 'bg-orange-50 text-orange-700 ring-orange-600/20',
  URGENT: 'bg-rose-600 text-white ring-rose-600',
}

const badge = 'inline-flex items-center whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset'

export function TicketStatusBadge({ status }: { status: string }) {
  return <span className={`${badge} ${statusTones[status] ?? statusTones.CLOSED}`}>{ticketStatusLabel(status)}</span>
}

export function PriorityBadge({ priority }: { priority: string }) {
  return <span className={`${badge} ${priorityTones[priority] ?? priorityTones.NORMAL}`}>{priorityLabel(priority)}</span>
}

export function OverdueBadge() {
  return <span className={`${badge} bg-rose-50 text-rose-700 ring-rose-600/20`}>{t('Overdue')}</span>
}

export function Stars({ rating }: { rating: number }) {
  return (
    <span className="text-amber-500" aria-label={t('{{rating}} out of 5', { rating })}>
      {'★'.repeat(rating)}
      <span className="text-slate-300">{'★'.repeat(5 - rating)}</span>
    </span>
  )
}
