import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { activityLogApi, type AuditEvent } from '../api/activityLogApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { getDropdownItemsByIds } from '../../../components/common/SearchableDropdown/dropdownApi'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'
import { currentLocale } from '../../../i18n'

const actionLabel = (action: string) => t(action.replace(/[._]/g, ' ').replace(/^\w/, (c) => c.toUpperCase()))

/** Summarises which fields changed between the before/after JSON snapshots of an audit event. */
function changes(event: AuditEvent): string {
  const parse = (value: string | null) => {
    try {
      return value ? (JSON.parse(value) as Record<string, unknown>) : {}
    } catch {
      return {}
    }
  }
  const before = parse(event.beforeValues)
  const after = parse(event.afterValues)
  const keys = [...new Set([...Object.keys(before), ...Object.keys(after)])].filter(
    (key) => JSON.stringify(before[key]) !== JSON.stringify(after[key]),
  )
  return keys
    .slice(0, 6)
    .map((key) => {
      const from = before[key]
      const to = after[key]
      return from === undefined ? `${key}: ${String(to)}` : `${key}: ${String(from)} → ${String(to)}`
    })
    .join(' · ')
}

export default function ActivityLogPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const [page, setPage] = useState(1)
  const [action, setAction] = useState('')
  const events = useQuery({
    queryKey: ['activity-log', o, c, page, action],
    queryFn: () => activityLogApi.list(o!, c!, page, action),
    enabled: !!o && !!c,
  })
  const actions = useQuery({ queryKey: ['activity-log-actions', o, c], queryFn: () => activityLogApi.actions(o!, c!), enabled: !!o && !!c })
  const actorIds = [...new Set(events.data?.items.map((e) => e.actorUserId) ?? [])]
  const actors = useQuery({
    meta: { silent: true },
    queryKey: ['activity-log-actors', actorIds.join(',')],
    queryFn: () => getDropdownItemsByIds('users', actorIds),
    enabled: actorIds.length > 0,
  })
  const actorName = (id: string) => actors.data?.items.find((x) => x.value === id)?.label ?? id
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to view its activity log.')}</p>
  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Activity log')}</h1>
          <p className="mt-1 text-sm text-slate-600">
            {t('Resident registrations, approvals and unit assignments in the selected Community.')}
          </p>
        </div>
        <select
          aria-label={t('Filter by action')}
          className="w-full sm:w-64"
          value={action}
          onChange={(e) => {
            setAction(e.target.value)
            setPage(1)
          }}
        >
          <option value="">{t('All actions')}</option>
          {actions.data?.map((a) => (
            <option key={a} value={a}>
              {actionLabel(a)}
            </option>
          ))}
        </select>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {events.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading activity…')}</p>}
        {events.isError && (
          <p role="alert" className="p-6 text-sm text-rose-600">
            {t(events.error.message)}
          </p>
        )}
        {events.data && (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3">{t('When')}</th>
                    <th className="px-4 py-3">{t('Action')}</th>
                    <th className="px-4 py-3">{t('By')}</th>
                    <th className="px-4 py-3">{t('Resident')}</th>
                    <th className="px-4 py-3">{t('Changes')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {events.data.items.map((e) => (
                    <tr key={e.id}>
                      <td className="whitespace-nowrap px-4 py-3 text-slate-500">
                        {new Date(e.occurredAt).toLocaleString(currentLocale())}
                      </td>
                      <td className="px-4 py-3 font-medium">{actionLabel(e.action)}</td>
                      <td className="px-4 py-3">{actorName(e.actorUserId)}</td>
                      <td className="px-4 py-3">
                        {e.residentId ? (
                          <Link className="text-indigo-600" to={`/residents/${e.residentId}`}>
                            {t('View')}
                          </Link>
                        ) : (
                          '—'
                        )}
                      </td>
                      <td className="px-4 py-3 text-xs text-slate-500">{changes(e) || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {events.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No activity recorded yet.')}</p>}
            </div>
            <Pagination page={page} pageSize={20} totalCount={events.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
