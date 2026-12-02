import { statusLabel, statusTone } from '../gateLabels'

export function GateBadge({ status }: { status: string }) {
  return (
    <span
      className={`inline-flex items-center whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset ${statusTone(status)}`}
    >
      {statusLabel(status)}
    </span>
  )
}
