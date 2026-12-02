import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSearchParams } from 'react-router-dom'
import { gateApi, helpCategories, visitStatuses, visitorTypes, type DailyHelp, type Scope } from '../api/gateApi'
import { GateBadge } from '../components/GateBadge'
import { formatTime, statusLabel, typeLabel } from '../gateLabels'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { ShowInactiveToggle, StatusBadge } from '../../../components/common/InactiveRecords/InactiveRecords'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { Button } from '../../../design-system/components/Button'
import { Input, SearchInput } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { PhotoField, PhotoThumb } from '../../../components/common/Files/PhotoField'
import { t } from '../../../i18n'

const tabs = [
  { id: 'visitors', label: 'Visitors' },
  { id: 'passes', label: 'Pre-approvals' },
  { id: 'daily-help', label: 'Daily help' },
  { id: 'attendance', label: 'Attendance' },
  { id: 'vehicles', label: 'Vehicles' },
  { id: 'alerts', label: 'Alerts' },
] as const

export default function GateRecordsPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const [params, setParams] = useSearchParams()
  const tab = tabs.find((x) => x.id === params.get('tab'))?.id ?? 'visitors'
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to view its gate records.')}</p>
  const scope = { organizationId: o, communityId: c }
  return (
    <section>
      <h1 className="text-2xl font-bold">{t('Gate records')}</h1>
      <p className="mt-1 text-sm text-slate-600">{t('Everything that happened at the gate of the selected Community.')}</p>
      <div role="tablist" aria-label={t('Gate records')} className="mt-6 flex gap-1 overflow-x-auto border-b border-slate-200">
        {tabs.map((x) => (
          <button
            key={x.id}
            type="button"
            role="tab"
            aria-selected={tab === x.id}
            onClick={() => setParams({ tab: x.id })}
            className={`whitespace-nowrap border-b-2 px-4 py-2.5 text-sm font-medium transition ${tab === x.id ? 'border-indigo-600 text-indigo-700' : 'border-transparent text-slate-600 hover:text-slate-900'}`}
          >
            {t(x.label)}
          </button>
        ))}
      </div>
      <div role="tabpanel" className="mt-6">
        {tab === 'visitors' && <VisitorsTab scope={scope} />}
        {tab === 'passes' && <PassesTab scope={scope} />}
        {tab === 'daily-help' && <DailyHelpTab scope={scope} />}
        {tab === 'attendance' && <AttendanceTab scope={scope} />}
        {tab === 'vehicles' && <VehiclesTab scope={scope} />}
        {tab === 'alerts' && <AlertsTab scope={scope} />}
      </div>
    </section>
  )
}

function Panel({ children }: { children: React.ReactNode }) {
  return <div className={`${ui.panel} overflow-hidden`}>{children}</div>
}

function Empty({ show, text }: { show: boolean; text: string }) {
  return show ? <p className="p-6 text-center text-sm text-slate-500">{t(text)}</p> : null
}

function VisitorsTab({ scope }: { scope: Scope }) {
  const [filter, setFilter] = useState({ status: '', visitorType: '', from: '', to: '', search: '', page: 1 })
  const search = useDebouncedValue(filter.search)
  const set = (key: keyof typeof filter, value: string) => setFilter((f) => ({ ...f, [key]: value, page: 1 }))
  const visits = useQuery({
    queryKey: ['gate-log', scope, { ...filter, search }],
    queryFn: () => gateApi.visitLog(scope, { ...filter, search }),
  })
  return (
    <>
      <div className="mb-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
        <SearchInput
          className="sm:w-full"
          placeholder={t('Name, company, flat, vehicle…')}
          value={filter.search}
          onChange={(e) => set('search', e.target.value)}
          aria-label={t('Search visitors')}
        />
        <select className={ui.select} aria-label={t('Status')} value={filter.status} onChange={(e) => set('status', e.target.value)}>
          <option value="">{t('All statuses')}</option>
          {visitStatuses.map((s) => (
            <option key={s} value={s}>
              {statusLabel(s)}
            </option>
          ))}
        </select>
        <select
          className={ui.select}
          aria-label={t('Visitor type')}
          value={filter.visitorType}
          onChange={(e) => set('visitorType', e.target.value)}
        >
          <option value="">{t('All types')}</option>
          {visitorTypes.map((v) => (
            <option key={v} value={v}>
              {typeLabel(v)}
            </option>
          ))}
        </select>
        <Input type="date" aria-label={t('From')} value={filter.from} onChange={(e) => set('from', e.target.value)} />
        <Input type="date" aria-label={t('To')} value={filter.to} onChange={(e) => set('to', e.target.value)} />
      </div>
      <Panel>
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead>
              <tr>
                <th>{t('Arrived')}</th>
                <th>{t('Visitor')}</th>
                <th>{t('Flat')}</th>
                <th>{t('Status')}</th>
                <th>{t('In')}</th>
                <th>{t('Out')}</th>
              </tr>
            </thead>
            <tbody>
              {visits.data?.items.map((v) => (
                <tr key={v.id}>
                  <td className="whitespace-nowrap text-slate-500">{formatTime(v.requestedAt)}</td>
                  <td>
                    <div className="flex items-center gap-3">
                      <PhotoThumb url={v.photoUrl} name={v.visitorName} size="sm" />
                      <div>
                        <p className="font-medium">{v.visitorName}</p>
                        <p className="text-xs text-slate-500">
                          {typeLabel(v.visitorType)}
                          {v.company ? ` · ${v.company}` : ''}
                          {v.vehicleNumber ? ` · ${v.vehicleNumber}` : ''}
                          {v.source === 'PRE_APPROVED' ? ` · ${t('Pre-approved')}` : ''}
                        </p>
                      </div>
                    </div>
                  </td>
                  <td>{v.unitLabel}</td>
                  <td>
                    <GateBadge status={v.status} />
                    {v.decisionNote && <p className="mt-1 max-w-56 text-xs text-slate-500">{t(v.decisionNote)}</p>}
                  </td>
                  <td className="whitespace-nowrap text-slate-500">{formatTime(v.checkedInAt ?? v.collectedAt)}</td>
                  <td className="whitespace-nowrap text-slate-500">{formatTime(v.checkedOutAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Empty show={visits.data?.items.length === 0} text="No visitors match these filters." />
        </div>
        {visits.data && (
          <Pagination
            page={filter.page}
            pageSize={20}
            totalCount={visits.data.totalCount}
            onPageChange={(page) => setFilter((f) => ({ ...f, page }))}
          />
        )}
      </Panel>
    </>
  )
}

function PassesTab({ scope }: { scope: Scope }) {
  const [activeOnly, setActiveOnly] = useState(false)
  const [page, setPage] = useState(1)
  const passes = useQuery({ queryKey: ['gate-passes', scope, activeOnly, page], queryFn: () => gateApi.passes(scope, activeOnly, page) })
  return (
    <>
      <label className="mb-4 flex items-center gap-2 text-sm text-slate-700">
        <input
          type="checkbox"
          checked={activeOnly}
          onChange={(e) => {
            setActiveOnly(e.target.checked)
            setPage(1)
          }}
        />
        {t('Only passes that can still be used')}
      </label>
      <Panel>
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead>
              <tr>
                <th>{t('Visitor')}</th>
                <th>{t('Flat')}</th>
                <th>{t('Valid')}</th>
                <th>{t('Entries')}</th>
                <th>{t('Status')}</th>
              </tr>
            </thead>
            <tbody>
              {passes.data?.items.map((p) => (
                <tr key={p.id}>
                  <td>
                    <p className="font-medium">{p.visitorName}</p>
                    <p className="text-xs text-slate-500">
                      {typeLabel(p.visitorType)}
                      {p.company ? ` · ${p.company}` : ''}
                    </p>
                  </td>
                  <td>{p.unitLabel}</td>
                  <td className="whitespace-nowrap text-xs text-slate-500">
                    {formatTime(p.validFrom)} → {formatTime(p.validUntil)}
                  </td>
                  <td>
                    {p.usedEntries}/{p.maxEntries}
                  </td>
                  <td>
                    <GateBadge status={p.status} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <Empty show={passes.data?.items.length === 0} text="No pre-approvals yet." />
        </div>
        {passes.data && <Pagination page={page} pageSize={20} totalCount={passes.data.totalCount} onPageChange={setPage} />}
      </Panel>
    </>
  )
}

function DailyHelpTab({ scope }: { scope: Scope }) {
  const canManage = useAuthStore((s) => s.hasPermission)(permissions.dailyHelpManage)
  const confirm = useConfirm()
  const queryClient = useQueryClient()
  const [search, setSearch] = useState('')
  const [includeInactive, setIncludeInactive] = useState(false)
  const [page, setPage] = useState(1)
  const [editing, setEditing] = useState<DailyHelp | 'new' | null>(null)
  const debounced = useDebouncedValue(search)
  const helpers = useQuery({
    queryKey: ['gate-helpers', scope, debounced, includeInactive, page],
    queryFn: () => gateApi.helpers(scope, debounced, includeInactive, page),
  })
  const refresh = () => queryClient.invalidateQueries({ queryKey: ['gate-helpers'] })
  const deactivate = useMutation({
    mutationFn: (id: string) => gateApi.deactivateHelper(id, scope),
    meta: { successMessage: 'Daily help deactivated.' },
    onSettled: refresh,
  })
  const reactivate = useMutation({
    mutationFn: (id: string) => gateApi.reactivateHelper(id, scope),
    meta: { successMessage: 'Daily help reactivated.' },
    onSettled: refresh,
  })
  const askDeactivate = async (h: DailyHelp) => {
    if (
      await confirm({
        title: t('Deactivate daily help?'),
        message: t('{{name}} will no longer be able to enter with their passcode.', { name: h.name }),
        confirmLabel: t('Deactivate'),
        variant: 'danger',
      })
    )
      deactivate.mutate(h.id)
  }
  return (
    <>
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-3">
          <SearchInput
            placeholder={t('Name, phone or category')}
            aria-label={t('Search daily help')}
            value={search}
            onChange={(e) => {
              setSearch(e.target.value)
              setPage(1)
            }}
          />
          <ShowInactiveToggle
            checked={includeInactive}
            onChange={(v) => {
              setIncludeInactive(v)
              setPage(1)
            }}
          />
        </div>
        {canManage && <Button onClick={() => setEditing('new')}>{t('Add daily help')}</Button>}
      </div>
      {editing && (
        <HelperForm
          key={editing === 'new' ? 'new' : editing.id}
          scope={scope}
          helper={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
          onSaved={refresh}
        />
      )}
      <Panel>
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead>
              <tr>
                <th>{t('Name')}</th>
                <th>{t('Category')}</th>
                <th>{t('Flats')}</th>
                <th>{t('Passcode')}</th>
                <th>{t('Now')}</th>
                <th>{t('Status')}</th>
                {canManage && <th className="text-right">{t('Actions')}</th>}
              </tr>
            </thead>
            <tbody>
              {helpers.data?.items.map((h) => (
                <tr key={h.id}>
                  <td>
                    <div className="flex items-center gap-3">
                      <PhotoThumb url={h.photoUrl} name={h.name} size="sm" />
                      <div>
                        <p className="font-medium">{h.name}</p>
                        {h.phone && <p className="text-xs text-slate-500">{h.phone}</p>}
                      </div>
                    </div>
                  </td>
                  <td>{typeLabel(h.category)}</td>
                  <td className="max-w-64 text-xs">{h.units.map((u) => u.label).join(', ') || '—'}</td>
                  <td className="font-mono">{h.passcode}</td>
                  <td>
                    {h.isInside ? (
                      <GateBadge status="CHECKED_IN" />
                    ) : (
                      <span className="text-xs text-slate-500">{h.lastCheckIn ? `${t('Last')}: ${formatTime(h.lastCheckIn)}` : '—'}</span>
                    )}
                  </td>
                  <td>
                    <StatusBadge active={h.isActive} />
                  </td>
                  {canManage && (
                    <td className="text-right">
                      <div className="flex justify-end gap-2">
                        <Button variant="secondary" onClick={() => setEditing(h)}>
                          {t('Edit')}
                        </Button>
                        {h.isActive ? (
                          <Button variant="danger" onClick={() => askDeactivate(h)}>
                            {t('Deactivate')}
                          </Button>
                        ) : (
                          <Button variant="secondary" onClick={() => reactivate.mutate(h.id)}>
                            {t('Reactivate')}
                          </Button>
                        )}
                      </div>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
          <Empty show={helpers.data?.items.length === 0} text="No daily help registered yet." />
        </div>
        {helpers.data && <Pagination page={page} pageSize={20} totalCount={helpers.data.totalCount} onPageChange={setPage} />}
      </Panel>
    </>
  )
}

function HelperForm({
  scope,
  helper,
  onClose,
  onSaved,
}: {
  scope: Scope
  helper: DailyHelp | null
  onClose: () => void
  onSaved: () => void
}) {
  const [name, setName] = useState(helper?.name ?? '')
  const [phone, setPhone] = useState(helper?.phone ?? '')
  const [category, setCategory] = useState(helper?.category ?? 'MAID')
  const [unitIds, setUnitIds] = useState<string[]>(helper?.units.map((u) => u.unitId) ?? [])
  // undefined = keep the current photo, an id = new photo, null = remove it.
  const [photo, setPhoto] = useState<string | null | undefined>(undefined)
  const save = useMutation({
    mutationFn: () => {
      const input = { ...scope, name, phone, category, unitIds, photoFileId: photo ?? undefined, removePhoto: photo === null }
      return helper ? gateApi.updateHelper(helper.id, input) : gateApi.createHelper(input)
    },
    meta: { successMessage: helper ? 'Daily help updated.' : 'Daily help registered.' },
    onSettled: (data) => {
      onSaved()
      if (data) onClose()
    },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    save.mutate()
  }
  return (
    <form onSubmit={submit} className={`${ui.panel} mb-6 p-5`}>
      <h2 className="text-lg font-semibold">{helper ? t('Edit daily help') : t('Add daily help')}</h2>
      {!helper && <p className="mt-1 text-sm text-slate-600">{t('A 6-digit passcode is created for them to use at the gate.')}</p>}
      <div className="mt-4 grid gap-4 sm:grid-cols-3">
        <div className="sm:col-span-3">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Photo (helps guards recognise them)')}</span>
          <PhotoField purpose="DAILY_HELP_PHOTO" currentUrl={helper?.photoUrl} name={name} onChange={setPhoto} />
        </div>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Name')}</span>
          <Input required maxLength={100} value={name} onChange={(e) => setName(e.target.value)} />
        </label>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Phone (optional)')}</span>
          <Input type="tel" maxLength={16} pattern="[+]?[0-9]{7,15}" value={phone} onChange={(e) => setPhone(e.target.value)} />
        </label>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Category')}</span>
          <select className={ui.select} value={category} onChange={(e) => setCategory(e.target.value)}>
            {helpCategories.map((x) => (
              <option key={x} value={x}>
                {typeLabel(x)}
              </option>
            ))}
          </select>
        </label>
        <div className="sm:col-span-3">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Works for flats')}</span>
          <SearchableDropdown
            multiple
            dropdownKey={`units:${scope.organizationId}:${scope.communityId}`}
            value={unitIds}
            onChange={(value) => setUnitIds((value as string[] | null) ?? [])}
            placeholder={t('Search flat')}
          />
        </div>
      </div>
      <div className="mt-5 flex gap-2">
        <Button type="submit" disabled={!name.trim() || save.isPending}>
          {t('Save')}
        </Button>
        <Button variant="secondary" onClick={onClose}>
          {t('Cancel')}
        </Button>
      </div>
    </form>
  )
}

function AttendanceTab({ scope }: { scope: Scope }) {
  const [date, setDate] = useState(new Date().toISOString().slice(0, 10))
  const [page, setPage] = useState(1)
  const rows = useQuery({
    queryKey: ['gate-attendance', scope, date, page],
    queryFn: () => gateApi.attendance(scope, undefined, date || undefined, page),
  })
  const duration = (from: string, to: string | null) => {
    if (!to) return t('Inside')
    const minutes = Math.round((new Date(to).getTime() - new Date(from).getTime()) / 60000)
    return `${Math.floor(minutes / 60)}h ${minutes % 60}m`
  }
  return (
    <>
      <label className="mb-4 flex items-center gap-2 text-sm text-slate-700">
        {t('Date')}
        <Input
          type="date"
          className="w-44"
          value={date}
          onChange={(e) => {
            setDate(e.target.value)
            setPage(1)
          }}
        />
      </label>
      <Panel>
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead>
              <tr>
                <th>{t('Name')}</th>
                <th>{t('Category')}</th>
                <th>{t('In')}</th>
                <th>{t('Out')}</th>
                <th>{t('Duration')}</th>
              </tr>
            </thead>
            <tbody>
              {rows.data?.items.map((a) => (
                <tr key={a.id}>
                  <td className="font-medium">{a.dailyHelpName}</td>
                  <td>{typeLabel(a.category)}</td>
                  <td className="whitespace-nowrap text-slate-500">{formatTime(a.checkedInAt)}</td>
                  <td className="whitespace-nowrap text-slate-500">{formatTime(a.checkedOutAt)}</td>
                  <td>{duration(a.checkedInAt, a.checkedOutAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Empty show={rows.data?.items.length === 0} text="No attendance on this date." />
        </div>
        {rows.data && <Pagination page={page} pageSize={20} totalCount={rows.data.totalCount} onPageChange={setPage} />}
      </Panel>
    </>
  )
}

function VehiclesTab({ scope }: { scope: Scope }) {
  const [number, setNumber] = useState('')
  const [page, setPage] = useState(1)
  const debounced = useDebouncedValue(number)
  const rows = useQuery({ queryKey: ['gate-vehicles', scope, debounced, page], queryFn: () => gateApi.vehicles(scope, debounced, page) })
  return (
    <>
      <SearchInput
        className="mb-4"
        placeholder={t('Vehicle number')}
        aria-label={t('Search vehicles')}
        value={number}
        onChange={(e) => {
          setNumber(e.target.value)
          setPage(1)
        }}
      />
      <Panel>
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead>
              <tr>
                <th>{t('Vehicle number')}</th>
                <th>{t('Type')}</th>
                <th>{t('Flat')}</th>
                <th>{t('Description')}</th>
              </tr>
            </thead>
            <tbody>
              {rows.data?.items.map((v) => (
                <tr key={v.id}>
                  <td className="font-mono font-medium">{v.registrationNumber}</td>
                  <td>{typeLabel(v.vehicleType)}</td>
                  <td>{v.unitLabel}</td>
                  <td>{v.description ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Empty show={rows.data?.items.length === 0} text="No vehicles registered yet. Residents add them in the mobile app." />
        </div>
        {rows.data && <Pagination page={page} pageSize={20} totalCount={rows.data.totalCount} onPageChange={setPage} />}
      </Panel>
    </>
  )
}

function AlertsTab({ scope }: { scope: Scope }) {
  const [page, setPage] = useState(1)
  const rows = useQuery({ queryKey: ['gate-alerts', scope, page], queryFn: () => gateApi.alertHistory(scope, page) })
  return (
    <Panel>
      <div className="overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead>
            <tr>
              <th>{t('Raised')}</th>
              <th>{t('Type')}</th>
              <th>{t('Flat')}</th>
              <th>{t('Message')}</th>
              <th>{t('Status')}</th>
              <th>{t('Resolved')}</th>
            </tr>
          </thead>
          <tbody>
            {rows.data?.items.map((a) => (
              <tr key={a.id}>
                <td className="whitespace-nowrap text-slate-500">{formatTime(a.raisedAt)}</td>
                <td className="font-medium">{typeLabel(a.alertType)}</td>
                <td>{a.unitLabel ?? '—'}</td>
                <td className="max-w-72">{a.message ?? '—'}</td>
                <td>
                  <GateBadge status={a.status} />
                </td>
                <td className="whitespace-nowrap text-slate-500">{formatTime(a.resolvedAt)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <Empty show={rows.data?.items.length === 0} text="No emergency alerts have been raised." />
      </div>
      {rows.data && <Pagination page={page} pageSize={20} totalCount={rows.data.totalCount} onPageChange={setPage} />}
    </Panel>
  )
}
