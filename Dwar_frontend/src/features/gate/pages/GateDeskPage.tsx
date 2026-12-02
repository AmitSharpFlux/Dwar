import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { gateApi, visitorTypes, type CodeMatch, type GateVisit, type Scope, type VisitorType } from '../api/gateApi'
import { GateBadge } from '../components/GateBadge'
import { formatTime, typeLabel } from '../gateLabels'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { PhotoField, PhotoThumb } from '../../../components/common/Files/PhotoField'
import { t } from '../../../i18n'

/** The gate refreshes on its own so guards see residents' answers without reloading. */
const REFRESH_MS = 10_000

export default function GateDeskPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to open its gate desk.')}</p>
  return <GateDesk scope={{ organizationId: o, communityId: c }} />
}

function GateDesk({ scope }: { scope: Scope }) {
  const queryClient = useQueryClient()
  const refresh = () => queryClient.invalidateQueries({ queryKey: ['gate-desk'] })
  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold">{t('Gate desk')}</h1>
        <p className="mt-1 text-sm text-slate-600">
          {t('Log visitors, check codes and let people in and out. This page refreshes every 10 seconds.')}
        </p>
      </div>
      <AlertsBanner scope={scope} onChange={refresh} />
      <div className="grid gap-6 xl:grid-cols-2">
        <CodePanel scope={scope} onDone={refresh} />
        <WalkInPanel scope={scope} onDone={refresh} />
      </div>
      <ActiveVisits scope={scope} onChange={refresh} />
      <div className="grid gap-6 xl:grid-cols-2">
        <HelpersInside scope={scope} onChange={refresh} />
        <VehicleLookup scope={scope} />
      </div>
    </section>
  )
}

function AlertsBanner({ scope, onChange }: { scope: Scope; onChange: () => void }) {
  const alerts = useQuery({
    queryKey: ['gate-desk', 'alerts', scope],
    queryFn: () => gateApi.openAlerts(scope),
    refetchInterval: REFRESH_MS,
  })
  const ack = useMutation({
    mutationFn: (id: string) => gateApi.acknowledge(id, scope),
    meta: { successMessage: 'Alert acknowledged.' },
    onSettled: onChange,
  })
  const resolve = useMutation({
    mutationFn: (id: string) => gateApi.resolve(id, scope),
    meta: { successMessage: 'Alert resolved.' },
    onSettled: onChange,
  })
  const items = alerts.data?.items ?? []
  if (items.length === 0) return null
  return (
    <div role="alert" className="rounded-xl border border-rose-300 bg-rose-50 p-4">
      <h2 className="font-semibold text-rose-800">{t('Emergency alerts')}</h2>
      <ul className="mt-3 space-y-3">
        {items.map((a) => (
          <li key={a.id} className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-white p-3 shadow-sm">
            <div>
              <p className="font-medium text-rose-800">
                {typeLabel(a.alertType)} · {a.unitLabel ?? t('Unknown flat')}
              </p>
              {a.message && <p className="text-sm text-slate-700">{a.message}</p>}
              <p className="text-xs text-slate-500">{formatTime(a.raisedAt)}</p>
            </div>
            <div className="flex items-center gap-2">
              <GateBadge status={a.status} />
              {a.status === 'OPEN' && (
                <Button variant="danger" onClick={() => ack.mutate(a.id)} disabled={ack.isPending}>
                  {t('Acknowledge')}
                </Button>
              )}
              <Button variant="secondary" onClick={() => resolve.mutate(a.id)} disabled={resolve.isPending}>
                {t('Resolve')}
              </Button>
            </div>
          </li>
        ))}
      </ul>
    </div>
  )
}

function CodePanel({ scope, onDone }: { scope: Scope; onDone: () => void }) {
  const [code, setCode] = useState('')
  const [match, setMatch] = useState<CodeMatch | null>(null)
  const [guests, setGuests] = useState(1)
  // No onError here: the global handler shows the server's message (e.g. "No pass, daily help or parcel has this code.").
  const verify = useMutation({ mutationFn: () => gateApi.verifyCode(scope, code), onMutate: () => setMatch(null), onSuccess: setMatch })
  const done = () => {
    setMatch(null)
    setCode('')
    setGuests(1)
    onDone()
  }
  const letIn = useMutation({
    mutationFn: (passId: string) => gateApi.passCheckIn(passId, scope, guests),
    meta: { successMessage: 'Visitor checked in.' },
    onSettled: done,
  })
  const toggle = useMutation({
    mutationFn: (id: string) => gateApi.toggleHelp(id, scope),
    meta: { successMessage: 'Daily help attendance recorded.' },
    onSettled: done,
  })
  const collect = useMutation({
    mutationFn: (id: string) => gateApi.collect(id, scope, code),
    meta: { successMessage: 'Parcel handed over.' },
    onSettled: done,
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    if (/^[0-9]{6}$/.test(code)) verify.mutate()
  }
  return (
    <div className={`${ui.panel} p-5`}>
      <h2 className="text-lg font-semibold">{t('Enter a code')}</h2>
      <p className="mt-1 text-sm text-slate-600">{t('Pre-approval codes, daily help passcodes and parcel collection codes.')}</p>
      <form onSubmit={submit} className="mt-4 flex gap-2">
        <Input
          aria-label={t('6-digit code')}
          inputMode="numeric"
          autoComplete="off"
          maxLength={6}
          pattern="[0-9]{6}"
          placeholder="123456"
          className="max-w-40 text-center font-mono text-lg tracking-widest"
          value={code}
          onChange={(e) => {
            setCode(e.target.value.replace(/\D/g, ''))
            setMatch(null)
          }}
        />
        <Button type="submit" disabled={code.length !== 6 || verify.isPending}>
          {t('Check code')}
        </Button>
      </form>
      {match?.kind === 'PASS' && match.pass && (
        <div className="mt-4 rounded-lg border border-emerald-200 bg-emerald-50 p-4">
          <p className="font-semibold text-emerald-800">{t('Pre-approved visitor')}</p>
          <p className="mt-1 text-sm">
            <strong>{match.pass.visitorName}</strong> · {typeLabel(match.pass.visitorType)}
            {match.pass.company ? ` · ${match.pass.company}` : ''}
          </p>
          <p className="text-sm text-slate-700">
            {t('For')} {match.pass.unitLabel} · {t('Entries used')}: {match.pass.usedEntries}/{match.pass.maxEntries}
          </p>
          <div className="mt-3 flex items-center gap-2">
            <label className="text-sm text-slate-700" htmlFor="pass-guests">
              {t('People')}
            </label>
            <Input
              id="pass-guests"
              type="number"
              min={1}
              max={50}
              className="w-20"
              value={guests}
              onChange={(e) => setGuests(Number(e.target.value) || 1)}
            />
            <Button onClick={() => letIn.mutate(match.pass!.id)} disabled={letIn.isPending}>
              {t('Let in')}
            </Button>
          </div>
        </div>
      )}
      {match?.kind === 'DAILY_HELP' && match.dailyHelp && (
        <div className="mt-4 rounded-lg border border-indigo-200 bg-indigo-50 p-4">
          <div className="flex items-center gap-4">
            <PhotoThumb url={match.dailyHelp.photoUrl} name={match.dailyHelp.name} size="lg" />
            <div>
              <p className="font-semibold text-indigo-800">{t('Daily help')}</p>
              <p className="mt-1 text-sm">
                <strong>{match.dailyHelp.name}</strong> · {typeLabel(match.dailyHelp.category)}
              </p>
              <p className="text-sm text-slate-700">{match.dailyHelp.units.map((u) => u.label).join(', ') || t('No flats linked')}</p>
            </div>
          </div>
          <Button className="mt-3" onClick={() => toggle.mutate(match.dailyHelp!.id)} disabled={toggle.isPending}>
            {match.dailyHelp.isInside ? t('Check out') : t('Check in')}
          </Button>
        </div>
      )}
      {match?.kind === 'PARCEL' && match.parcel && (
        <div className="mt-4 rounded-lg border border-amber-200 bg-amber-50 p-4">
          <p className="font-semibold text-amber-800">{t('Parcel waiting at the gate')}</p>
          <p className="mt-1 text-sm">
            {match.parcel.company ?? match.parcel.visitorName} · {t('For')} {match.parcel.unitLabel}
          </p>
          <Button className="mt-3" onClick={() => collect.mutate(match.parcel!.id)} disabled={collect.isPending}>
            {t('Hand over parcel')}
          </Button>
        </div>
      )}
    </div>
  )
}

function WalkInPanel({ scope, onDone }: { scope: Scope; onDone: () => void }) {
  const empty = {
    unitId: null as string | null,
    visitorType: 'GUEST' as VisitorType,
    visitorName: '',
    visitorPhone: '',
    company: '',
    vehicleNumber: '',
    guestCount: 1,
    leaveAtGate: false,
    photoFileId: null as string | null,
  }
  const [form, setForm] = useState(empty)
  const [unitLabel, setUnitLabel] = useState<string | null>(null)
  // Bumped after each save so the photo picker starts empty for the next visitor.
  const [formKey, setFormKey] = useState(0)
  const set = <K extends keyof typeof empty>(key: K, value: (typeof empty)[K]) => setForm((f) => ({ ...f, [key]: value }))
  const save = useMutation({
    mutationFn: () =>
      gateApi.walkIn({
        ...scope,
        ...form,
        unitId: form.unitId!,
        leaveAtGate: form.visitorType === 'DELIVERY' && form.leaveAtGate,
        photoFileId: form.photoFileId ?? undefined,
      }),
    meta: { successMessage: 'Visitor recorded.' },
    onSettled: (data) => {
      if (data) {
        setForm(empty)
        setUnitLabel(null)
        setFormKey((k) => k + 1)
      }
      onDone()
    },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    save.mutate()
  }
  return (
    <form onSubmit={submit} className={`${ui.panel} p-5`}>
      <h2 className="text-lg font-semibold">{t('New visitor')}</h2>
      <p className="mt-1 text-sm text-slate-600">{t('The residents of the flat are asked to approve in the app.')}</p>
      <div className="mt-4 grid gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Visitor photo (optional)')}</span>
          <PhotoField key={formKey} purpose="VISITOR_PHOTO" camera name={form.visitorName} onChange={(id) => set('photoFileId', id)} />
        </div>
        <div className="sm:col-span-2">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Flat')}</span>
          <SearchableDropdown
            dropdownKey={`units:${scope.organizationId}:${scope.communityId}`}
            value={form.unitId}
            selectedLabel={unitLabel}
            onChange={(value, item) => {
              set('unitId', (value as string | null) ?? null)
              setUnitLabel(item?.label ?? null)
            }}
            placeholder={t('Search flat')}
          />
        </div>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Visitor type')}</span>
          <select className={ui.select} value={form.visitorType} onChange={(e) => set('visitorType', e.target.value as VisitorType)}>
            {visitorTypes.map((v) => (
              <option key={v} value={v}>
                {typeLabel(v)}
              </option>
            ))}
          </select>
        </label>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Visitor name')}</span>
          <Input required maxLength={100} value={form.visitorName} onChange={(e) => set('visitorName', e.target.value)} />
        </label>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Phone (optional)')}</span>
          <Input
            type="tel"
            maxLength={16}
            pattern="[+]?[0-9]{7,15}"
            value={form.visitorPhone}
            onChange={(e) => set('visitorPhone', e.target.value)}
          />
        </label>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Company (optional)')}</span>
          <Input maxLength={100} value={form.company} onChange={(e) => set('company', e.target.value)} />
        </label>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('Vehicle number (optional)')}</span>
          <Input maxLength={20} value={form.vehicleNumber} onChange={(e) => set('vehicleNumber', e.target.value.toUpperCase())} />
        </label>
        <label className="block">
          <span className="mb-1 block text-sm font-medium text-slate-700">{t('People')}</span>
          <Input type="number" min={1} max={50} value={form.guestCount} onChange={(e) => set('guestCount', Number(e.target.value) || 1)} />
        </label>
        {form.visitorType === 'DELIVERY' && (
          <label className="flex items-center gap-2 sm:col-span-2">
            <input type="checkbox" checked={form.leaveAtGate} onChange={(e) => set('leaveAtGate', e.target.checked)} />
            <span className="text-sm text-slate-700">{t('Leave the parcel at the gate (the resident gets a collection code)')}</span>
          </label>
        )}
      </div>
      <Button type="submit" className="mt-5" disabled={!form.unitId || !form.visitorName.trim() || save.isPending}>
        {form.leaveAtGate && form.visitorType === 'DELIVERY' ? t('Record parcel') : t('Ask resident')}
      </Button>
    </form>
  )
}

function ActiveVisits({ scope, onChange }: { scope: Scope; onChange: () => void }) {
  const confirm = useConfirm()
  const visits = useQuery({ queryKey: ['gate-desk', 'active', scope], queryFn: () => gateApi.active(scope), refetchInterval: REFRESH_MS })
  const checkIn = useMutation({
    mutationFn: ({ id, byPhone }: { id: string; byPhone: boolean }) => gateApi.checkIn(id, scope, byPhone),
    meta: { successMessage: 'Visitor checked in.' },
    onSettled: onChange,
  })
  const checkOut = useMutation({
    mutationFn: (id: string) => gateApi.checkOut(id, scope),
    meta: { successMessage: 'Visitor checked out.' },
    onSettled: onChange,
  })
  const confirmByPhone = async (v: GateVisit) => {
    const ok = await confirm({
      title: t('Resident confirmed by phone?'),
      message: t('Let {{name}} in only if a resident of {{flat}} confirmed on a call. This is recorded.', {
        name: v.visitorName,
        flat: v.unitLabel,
      }),
      confirmLabel: t('Let in'),
    })
    if (ok) checkIn.mutate({ id: v.id, byPhone: true })
  }
  const items = visits.data ?? []
  return (
    <div className={`${ui.panel} overflow-hidden`}>
      <div className="border-b border-slate-200 px-5 py-4">
        <h2 className="text-lg font-semibold">{t('At the gate now')}</h2>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead>
            <tr>
              <th>{t('Visitor')}</th>
              <th>{t('Flat')}</th>
              <th>{t('Status')}</th>
              <th>{t('Since')}</th>
              <th className="text-right">{t('Actions')}</th>
            </tr>
          </thead>
          <tbody>
            {items.map((v) => (
              <tr key={v.id}>
                <td>
                  <div className="flex items-center gap-3">
                    <PhotoThumb url={v.photoUrl} name={v.visitorName} size="sm" />
                    <div>
                      <p className="font-medium">{v.visitorName}</p>
                      <p className="text-xs text-slate-500">
                        {typeLabel(v.visitorType)}
                        {v.company ? ` · ${v.company}` : ''}
                        {v.vehicleNumber ? ` · ${v.vehicleNumber}` : ''}
                        {v.guestCount > 1 ? ` · ${v.guestCount} ${t('people')}` : ''}
                      </p>
                    </div>
                  </div>
                </td>
                <td>{v.unitLabel}</td>
                <td>
                  <div className="flex flex-wrap items-center gap-1">
                    <GateBadge status={v.status} />
                    {v.overstaying && (
                      <span className="rounded-full bg-rose-600 px-2 py-0.5 text-xs font-medium text-white">{t('Overstaying')}</span>
                    )}
                  </div>
                  {v.decisionNote && <p className="mt-1 text-xs text-slate-500">{t(v.decisionNote)}</p>}
                </td>
                <td className="whitespace-nowrap text-slate-500">{formatTime(v.checkedInAt ?? v.requestedAt)}</td>
                <td className="text-right">
                  <div className="flex justify-end gap-2">
                    {v.status === 'APPROVED' && (
                      <Button onClick={() => checkIn.mutate({ id: v.id, byPhone: false })} disabled={checkIn.isPending}>
                        {t('Let in')}
                      </Button>
                    )}
                    {(v.status === 'PENDING_APPROVAL' || v.status === 'EXPIRED') && (
                      <Button variant="secondary" onClick={() => confirmByPhone(v)}>
                        {t('Confirmed by phone')}
                      </Button>
                    )}
                    {v.status === 'CHECKED_IN' && (
                      <Button variant="secondary" onClick={() => checkOut.mutate(v.id)} disabled={checkOut.isPending}>
                        {t('Check out')}
                      </Button>
                    )}
                    {v.status === 'AT_GATE' && <span className="text-xs text-slate-500">{t('Waiting for collection code')}</span>}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {visits.isSuccess && items.length === 0 && (
          <p className="p-6 text-center text-sm text-slate-500">{t('Nobody at the gate right now.')}</p>
        )}
      </div>
    </div>
  )
}

function HelpersInside({ scope, onChange }: { scope: Scope; onChange: () => void }) {
  const inside = useQuery({
    queryKey: ['gate-desk', 'helpers-inside', scope],
    queryFn: () => gateApi.helpersInside(scope),
    refetchInterval: REFRESH_MS,
  })
  const out = useMutation({
    mutationFn: (id: string) => gateApi.toggleHelp(id, scope),
    meta: { successMessage: 'Daily help checked out.' },
    onSettled: onChange,
  })
  return (
    <div className={`${ui.panel} p-5`}>
      <h2 className="text-lg font-semibold">{t('Daily help inside')}</h2>
      <ul className="mt-3 divide-y divide-slate-100">
        {(inside.data ?? []).map((h) => (
          <li key={h.id} className="flex items-center justify-between gap-3 py-2">
            <div>
              <p className="font-medium">{h.name}</p>
              <p className="text-xs text-slate-500">
                {typeLabel(h.category)} · {h.units.map((u) => u.label).join(', ')} · {t('since')} {formatTime(h.lastCheckIn)}
              </p>
            </div>
            <Button variant="secondary" onClick={() => out.mutate(h.id)} disabled={out.isPending}>
              {t('Check out')}
            </Button>
          </li>
        ))}
      </ul>
      {inside.isSuccess && inside.data.length === 0 && <p className="mt-3 text-sm text-slate-500">{t('No daily help inside.')}</p>}
    </div>
  )
}

function VehicleLookup({ scope }: { scope: Scope }) {
  const [number, setNumber] = useState('')
  const [submitted, setSubmitted] = useState('')
  const result = useQuery({
    queryKey: ['gate-desk', 'vehicle', scope, submitted],
    queryFn: () => gateApi.vehicleLookup(scope, submitted),
    enabled: submitted.length >= 2,
  })
  return (
    <div className={`${ui.panel} p-5`}>
      <h2 className="text-lg font-semibold">{t('Find a vehicle')}</h2>
      <form
        className="mt-3 flex gap-2"
        onSubmit={(e) => {
          e.preventDefault()
          setSubmitted(number.trim())
        }}
      >
        <Input
          aria-label={t('Vehicle number')}
          placeholder="MH12AB1234"
          maxLength={20}
          value={number}
          onChange={(e) => setNumber(e.target.value.toUpperCase())}
        />
        <Button type="submit" variant="secondary" disabled={number.trim().length < 2}>
          {t('Search')}
        </Button>
      </form>
      {result.data && (
        <ul className="mt-3 divide-y divide-slate-100 text-sm">
          {result.data.items.map((v) => (
            <li key={v.id} className="py-2">
              <span className="font-mono font-medium">{v.registrationNumber}</span> · {typeLabel(v.vehicleType)} · {v.unitLabel}
              {v.description ? ` · ${v.description}` : ''}
            </li>
          ))}
          {result.data.items.length === 0 && <li className="py-2 text-slate-500">{t('No resident vehicle matches.')}</li>}
        </ul>
      )}
    </div>
  )
}
