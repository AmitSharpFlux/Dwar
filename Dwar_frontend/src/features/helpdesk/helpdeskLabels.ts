import { currentLocale, t } from '../../i18n'

/** English labels (keys for t()). */
const categoryLabels: Record<string, string> = {
  PLUMBING: 'Plumbing',
  ELECTRICAL: 'Electrical',
  CARPENTRY: 'Carpentry',
  LIFT: 'Lift',
  WATER_SUPPLY: 'Water supply',
  CLEANING: 'Cleaning',
  PEST_CONTROL: 'Pest control',
  SECURITY: 'Security',
  PARKING: 'Parking',
  NOISE: 'Noise',
  COMMON_AREA: 'Common area',
  OTHER: 'Other',
}
const statusLabels: Record<string, string> = {
  OPEN: 'Open',
  IN_PROGRESS: 'In progress',
  ON_HOLD: 'On hold',
  RESOLVED: 'Resolved',
  CLOSED: 'Closed',
  CANCELLED: 'Cancelled',
}
const priorityLabels: Record<string, string> = { LOW: 'Low', NORMAL: 'Normal', HIGH: 'High', URGENT: 'Urgent' }

export const categoryLabel = (c: string) => t(categoryLabels[c] ?? c)
export const ticketStatusLabel = (s: string) => t(statusLabels[s] ?? s)
export const priorityLabel = (p: string) => t(priorityLabels[p] ?? p)

export function formatDateTime(value: string | null | undefined) {
  if (!value) return '—'
  return new Date(value).toLocaleString(currentLocale(), { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })
}
