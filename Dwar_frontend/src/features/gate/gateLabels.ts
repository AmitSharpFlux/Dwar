import { currentLocale, t } from '../../i18n'

const statusLabels: Record<string, string> = {
  PENDING_APPROVAL: 'Waiting for resident',
  APPROVED: 'Approved',
  DENIED: 'Denied',
  EXPIRED: 'No answer',
  CHECKED_IN: 'Inside',
  CHECKED_OUT: 'Left',
  AT_GATE: 'Parcel at gate',
  COLLECTED: 'Collected',
  ACTIVE: 'Active',
  UPCOMING: 'Upcoming',
  USED: 'Used',
  CANCELLED: 'Cancelled',
  OPEN: 'Open',
  ACKNOWLEDGED: 'Acknowledged',
  RESOLVED: 'Resolved',
}

const typeLabels: Record<string, string> = {
  GUEST: 'Guest',
  DELIVERY: 'Delivery',
  CAB: 'Cab',
  SERVICE: 'Service',
  MAID: 'Maid',
  COOK: 'Cook',
  DRIVER: 'Driver',
  NANNY: 'Nanny',
  CAR_CLEANER: 'Car cleaner',
  GARDENER: 'Gardener',
  LAUNDRY: 'Laundry',
  OTHER: 'Other',
  CAR: 'Car',
  BIKE: 'Bike',
  SOS: 'SOS',
  MEDICAL: 'Medical',
  FIRE: 'Fire',
  SECURITY: 'Security',
}

export const statusLabel = (code: string) => t(statusLabels[code] ?? code)
export const typeLabel = (code: string) => t(typeLabels[code] ?? code)

/** Tailwind colours per status: [background, text]. */
export function statusTone(code: string): string {
  switch (code) {
    case 'APPROVED':
    case 'CHECKED_IN':
    case 'ACTIVE':
    case 'COLLECTED':
    case 'RESOLVED':
      return 'bg-emerald-50 text-emerald-700 ring-emerald-600/20'
    case 'PENDING_APPROVAL':
    case 'AT_GATE':
    case 'UPCOMING':
    case 'ACKNOWLEDGED':
      return 'bg-amber-50 text-amber-800 ring-amber-600/20'
    case 'DENIED':
    case 'EXPIRED':
    case 'OPEN':
      return 'bg-rose-50 text-rose-700 ring-rose-600/20'
    default:
      return 'bg-slate-100 text-slate-700 ring-slate-500/20'
  }
}

export const formatTime = (iso: string | null | undefined) =>
  iso ? new Date(iso).toLocaleString(currentLocale(), { dateStyle: 'medium', timeStyle: 'short' }) : '—'
