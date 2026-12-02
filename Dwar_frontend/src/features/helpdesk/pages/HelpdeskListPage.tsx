import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router-dom'
import { helpdeskApi, ticketCategories, ticketPriorities, ticketStatuses, type TicketFilter } from '../api/helpdeskApi'
import { categoryLabel, formatDateTime, priorityLabel, ticketStatusLabel } from '../helpdeskLabels'
import { OverdueBadge, PriorityBadge, Stars, TicketStatusBadge } from '../components/HelpdeskBadges'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { SearchInput } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

const REFRESH_MS = 30_000

/** Helpdesk tickets of the selected community: summary, filters and the ticket list. */
export default function HelpdeskListPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const has = useAuthStore((s) => s.hasPermission)
  const navigate = useNavigate()
  const seesAll = has(permissions.helpdeskView) || has(permissions.helpdeskManage)
  const [filter, setFilter] = useState<TicketFilter>({ status: 'ACTIVE', assigned: seesAll ? undefined : 'me', page: 1 })
  const [search, setSearch] = useState('')
  const debounced = useDebouncedValue(search, 300)
  const scope = o && c ? { organizationId: o, communityId: c } : null
  const set = (patch: Partial<TicketFilter>) => setFilter((f) => ({ ...f, ...patch, page: patch.page ?? 1 }))

  const summary = useQuery({
    queryKey: ['helpdesk-summary', scope],
    queryFn: () => helpdeskApi.summary(scope!),
    enabled: !!scope,
    refetchInterval: REFRESH_MS,
  })
  const tickets = useQuery({
    queryKey: ['helpdesk-tickets', scope, filter, debounced],
    queryFn: () => helpdeskApi.list(scope!, { ...filter, search: debounced || undefined }),
    enabled: !!scope,
    refetchInterval: REFRESH_MS,
  })

  if (!scope) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to view its helpdesk.')}</p>
  const s = summary.data
  const cards = [
    { label: 'Open', value: s?.open, onClick: () => set({ status: 'OPEN', overdueOnly: false }) },
    { label: 'In progress', value: s?.inProgress, onClick: () => set({ status: 'IN_PROGRESS', overdueOnly: false }) },
    { label: 'On hold', value: s?.onHold, onClick: () => set({ status: 'ON_HOLD', overdueOnly: false }) },
    {
      label: 'Overdue',
      value: s?.overdue,
      tone: s?.overdue ? 'text-rose-700' : undefined,
      onClick: () => set({ status: 'ACTIVE', overdueOnly: true }),
    },
    { label: 'Unassigned', value: s?.unassigned, onClick: () => set({ status: 'ACTIVE', assigned: 'unassigned', overdueOnly: false }) },
    { label: 'Resolved (30 days)', value: s?.resolvedLast30Days, onClick: () => set({ status: 'RESOLVED', overdueOnly: false }) },
  ]
  const select = (
    value: string | undefined,
    onChange: (v: string) => void,
    options: readonly string[],
    label: (x: string) => string,
    all: string,
  ) => (
    <select className={`${ui.select} w-auto min-w-36`} value={value ?? ''} onChange={(e) => onChange(e.target.value)}>
      <option value="">{t(all)}</option>
      {options.map((x) => (
        <option key={x} value={x}>
          {label(x)}
        </option>
      ))}
    </select>
  )

  return (
    <section>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Helpdesk')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Complaints and service requests from residents and staff.')}</p>
        </div>
        {has(permissions.helpdeskManage) && (
          <Link className={ui.primaryButton} to="/helpdesk/new">
            {t('New ticket')}
          </Link>
        )}
      </div>

      <div className="mt-6 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
        {cards.map((card) => (
          <button
            key={card.label}
            type="button"
            onClick={card.onClick}
            className={`${ui.panel} p-4 text-left transition hover:border-indigo-300`}
          >
            <p className="text-xs font-medium text-slate-500">{t(card.label)}</p>
            <p className={`mt-1 text-2xl font-bold ${card.tone ?? 'text-slate-900'}`}>{card.value ?? '–'}</p>
          </button>
        ))}
      </div>
      {s && (s.averageRating != null || s.averageResolutionHours != null) && (
        <p className="mt-3 text-sm text-slate-600">
          {s.averageRating != null && t('Average rating (30 days): {{rating}} / 5', { rating: s.averageRating })}
          {s.averageRating != null && s.averageResolutionHours != null && ' · '}
          {s.averageResolutionHours != null && t('Average time to resolve: {{hours}} h', { hours: s.averageResolutionHours })}
        </p>
      )}

      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        <div className="flex flex-wrap items-center gap-2 border-b border-slate-200 p-4">
          <SearchInput
            value={search}
            onChange={(e) => {
              setSearch(e.target.value)
              set({})
            }}
            placeholder={t('Search number, title, flat or name')}
            aria-label={t('Search tickets')}
          />
          <select
            className={`${ui.select} w-auto min-w-36`}
            value={filter.status ?? ''}
            onChange={(e) => set({ status: e.target.value || undefined })}
            aria-label={t('Status')}
          >
            <option value="ACTIVE">{t('All open')}</option>
            <option value="">{t('All statuses')}</option>
            {ticketStatuses.map((x) => (
              <option key={x} value={x}>
                {ticketStatusLabel(x)}
              </option>
            ))}
          </select>
          {select(filter.category, (v) => set({ category: v || undefined }), ticketCategories, categoryLabel, 'All categories')}
          {select(filter.priority, (v) => set({ priority: v || undefined }), ticketPriorities, priorityLabel, 'All priorities')}
          {seesAll && (
            <select
              className={`${ui.select} w-auto min-w-36`}
              value={filter.assigned ?? ''}
              onChange={(e) => set({ assigned: e.target.value || undefined })}
              aria-label={t('Assigned to')}
            >
              <option value="">{t('Anyone')}</option>
              <option value="me">{t('Assigned to me')}</option>
              <option value="unassigned">{t('Unassigned')}</option>
            </select>
          )}
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={!!filter.overdueOnly} onChange={(e) => set({ overdueOnly: e.target.checked })} />
            {t('Overdue only')}
          </label>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead>
              <tr>
                <th>#</th>
                <th>{t('Ticket')}</th>
                <th>{t('Flat')}</th>
                <th>{t('Priority')}</th>
                <th>{t('Status')}</th>
                <th>{t('Assigned to')}</th>
                <th>{t('Due')}</th>
                <th>{t('Last update')}</th>
              </tr>
            </thead>
            <tbody>
              {tickets.data?.items.map((x) => (
                <tr
                  key={x.id}
                  className="cursor-pointer hover:bg-slate-50"
                  onClick={() => navigate(`/helpdesk/${x.id}`)}
                  onKeyDown={(e) => e.key === 'Enter' && navigate(`/helpdesk/${x.id}`)}
                  tabIndex={0}
                >
                  <td className="font-mono text-slate-500">#{x.number}</td>
                  <td>
                    <p className="font-medium text-slate-900">{x.title}</p>
                    <p className="text-xs text-slate-500">
                      {categoryLabel(x.category)} · {x.raisedByName}
                      {x.reopenCount > 0 && ` · ${t('Reopened {{count}}×', { count: x.reopenCount })}`}
                    </p>
                  </td>
                  <td className="whitespace-nowrap">{x.isCommonArea ? t(x.unitLabel) : x.unitLabel}</td>
                  <td>
                    <PriorityBadge priority={x.priority} />
                  </td>
                  <td>
                    <div className="flex flex-wrap items-center gap-1">
                      <TicketStatusBadge status={x.status} />
                      {x.overdue && <OverdueBadge />}
                      {x.rating != null && <Stars rating={x.rating} />}
                    </div>
                  </td>
                  <td className="max-w-48 truncate">{x.assignedToName ?? <span className="text-slate-400">{t('Unassigned')}</span>}</td>
                  <td className={`whitespace-nowrap ${x.overdue ? 'font-medium text-rose-700' : 'text-slate-600'}`}>
                    {formatDateTime(x.dueAt)}
                  </td>
                  <td className="whitespace-nowrap text-slate-500">{formatDateTime(x.lastActivityAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          {tickets.data?.items.length === 0 && (
            <p className="p-6 text-center text-sm text-slate-500">{t('No tickets match these filters.')}</p>
          )}
        </div>
        {tickets.data && (
          <Pagination page={filter.page} pageSize={20} totalCount={tickets.data.totalCount} onPageChange={(page) => set({ page })} />
        )}
      </div>
    </section>
  )
}
