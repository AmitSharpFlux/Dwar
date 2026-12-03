import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { billingApi, lateFeeTypes, type BillingSettings, type Scope } from '../api/billingApi'
import { dateLabel, firstOfMonth, methodLabel, money, monthLabel } from '../billingLabels'
import { BillStatusBadge } from '../components/BillStatusBadge'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { fileUrl } from '../../../api/files'
import { Button } from '../../../design-system/components/Button'
import { Input, SearchInput } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

const tabs = [
  { id: 'bills', label: 'Bills' },
  { id: 'payments', label: 'Payments' },
  { id: 'dues', label: 'Dues by flat' },
  { id: 'settings', label: 'Settings' },
] as const

export default function BillingPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const canManage = useAuthStore((s) => s.hasPermission)(permissions.billingManage)
  const [params, setParams] = useSearchParams()
  const tab = tabs.find((x) => x.id === params.get('tab'))?.id ?? 'bills'
  const [period, setPeriod] = useState(firstOfMonth())
  const [generating, setGenerating] = useState(false)
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to view its billing.')}</p>
  const scope = { organizationId: o, communityId: c }

  return (
    <section>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Maintenance billing')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Monthly maintenance bills (area × rate per sq ft), payments and dues.')}</p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <label className="text-sm text-slate-600">
            <span className="sr-only">{t('Month')}</span>
            <input
              type="month"
              className={`${ui.input} w-44`}
              value={period.slice(0, 7)}
              onChange={(e) => e.target.value && setPeriod(`${e.target.value}-01`)}
            />
          </label>
          {canManage && <Button onClick={() => setGenerating(true)}>{t('Generate bills')}</Button>}
        </div>
      </div>

      <Summary scope={scope} period={period} />
      {generating && <GenerateDialog scope={scope} period={period} onClose={() => setGenerating(false)} />}

      <div role="tablist" aria-label={t('Billing')} className="mt-6 flex gap-1 overflow-x-auto border-b border-slate-200">
        {tabs
          .filter((x) => x.id !== 'settings' || canManage)
          .map((x) => (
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
        {tab === 'bills' && <BillsTab scope={scope} period={period} />}
        {tab === 'payments' && <PaymentsTab scope={scope} period={period} />}
        {tab === 'dues' && <DuesTab scope={scope} />}
        {tab === 'settings' && canManage && <SettingsTab scope={scope} />}
      </div>
    </section>
  )
}

function Summary({ scope, period }: { scope: Scope; period: string }) {
  const s = useQuery({ queryKey: ['billing-summary', scope, period], queryFn: () => billingApi.summary(scope, period) }).data
  const cards = [
    {
      label: 'Billed in {{month}}',
      value: s ? money(s.billed) : '–',
      sub: s ? t('{{paid}} of {{count}} bills paid', { paid: s.paidBills, count: s.bills }) : '',
    },
    { label: 'Collected in {{month}}', value: s ? money(s.collectedThisPeriod) : '–' },
    { label: 'Outstanding (all months)', value: s ? money(s.outstandingAll) : '–' },
    {
      label: 'Overdue',
      value: s ? money(s.overdueAmount) : '–',
      sub: s ? t('{{count}} bills', { count: s.overdueBills }) : '',
      tone: s?.overdueBills ? 'text-rose-700' : undefined,
    },
  ]
  return (
    <div className="mt-6 grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
      {cards.map((card) => (
        <div key={card.label} className={`${ui.panel} p-4`}>
          <p className="text-xs font-medium text-slate-500">{t(card.label, { month: monthLabel(period) })}</p>
          <p className={`mt-1 text-2xl font-bold ${card.tone ?? 'text-slate-900'}`}>{card.value}</p>
          {card.sub && <p className="text-xs text-slate-500">{card.sub}</p>}
        </div>
      ))}
    </div>
  )
}

function GenerateDialog({ scope, period, onClose }: { scope: Scope; period: string; onClose: () => void }) {
  const qc = useQueryClient()
  const preview = useQuery({ queryKey: ['billing-preview', scope, period], queryFn: () => billingApi.preview(scope, period) })
  const generate = useMutation({
    mutationFn: () => billingApi.generate(scope, period),
    meta: { successMessage: 'Bills generated.' },
    onSuccess: () => {
      void qc.invalidateQueries({ queryKey: ['billing-bills'] })
      void qc.invalidateQueries({ queryKey: ['billing-summary'] })
      void qc.invalidateQueries({ queryKey: ['billing-dues'] })
      onClose()
    },
  })
  const p = preview.data
  return (
    <div
      className="fixed inset-0 z-40 grid place-items-center bg-slate-900/40 p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="generate-title"
    >
      <div className={`${ui.panel} w-full max-w-lg p-6`}>
        <h2 id="generate-title" className="text-lg font-semibold">
          {t('Generate bills for {{month}}', { month: monthLabel(period) })}
        </h2>
        {preview.isLoading && <p className="mt-4 text-sm text-slate-500">{t('Loading…')}</p>}
        {p && !p.settingsReady && (
          <p className="mt-4 rounded-lg bg-amber-50 p-3 text-sm text-amber-800">{t('Set the rate per sq ft in the Settings tab first.')}</p>
        )}
        {p && p.settingsReady && (
          <div className="mt-4 space-y-3 text-sm">
            <p>
              {t('{{count}} flats will be billed, {{amount}} in total.', { count: p.toBill, amount: money(p.totalAmount) })}
              {p.alreadyBilled > 0 && ' ' + t('{{count}} already have a bill for this month.', { count: p.alreadyBilled })}
            </p>
            {p.missingArea.length > 0 && (
              <p className="rounded-lg bg-amber-50 p-3 text-amber-800">
                {t('No area entered (not billed): {{flats}}. Add the area on the Units page.', { flats: p.missingArea.join(', ') })}
              </p>
            )}
            <p className="text-slate-500">{t('Residents get the bill in the app and by email (PDF).')}</p>
          </div>
        )}
        <div className="mt-6 flex justify-end gap-2">
          <Button variant="secondary" onClick={onClose}>
            {t('Cancel')}
          </Button>
          <Button disabled={!p?.settingsReady || !p.toBill || generate.isPending} onClick={() => generate.mutate()}>
            {generate.isPending ? t('Generating…') : t('Generate {{count}} bills', { count: p?.toBill ?? 0 })}
          </Button>
        </div>
      </div>
    </div>
  )
}

function BillsTab({ scope, period }: { scope: Scope; period: string }) {
  const navigate = useNavigate()
  const [status, setStatus] = useState('')
  const [allMonths, setAllMonths] = useState(false)
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const debounced = useDebouncedValue(search, 300)
  const bills = useQuery({
    queryKey: ['billing-bills', scope, allMonths ? null : period, status, debounced, page],
    queryFn: () => billingApi.bills(scope, { period: allMonths ? undefined : period, status, search: debounced, page }),
  })
  return (
    <div className={`${ui.panel} overflow-hidden`}>
      <div className="flex flex-wrap items-center gap-2 border-b border-slate-200 p-4">
        <SearchInput
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
          placeholder={t('Search flat or bill number')}
          aria-label={t('Search bills')}
        />
        <select
          className={`${ui.select} w-auto min-w-36`}
          value={status}
          onChange={(e) => {
            setStatus(e.target.value)
            setPage(1)
          }}
          aria-label={t('Status')}
        >
          <option value="">{t('All bills')}</option>
          <option value="UNPAID">{t('Unpaid')}</option>
          <option value="OVERDUE">{t('Overdue')}</option>
          <option value="PAID">{t('Paid')}</option>
          <option value="CANCELLED">{t('Cancelled')}</option>
        </select>
        <label className="flex items-center gap-2 text-sm text-slate-700">
          <input type="checkbox" checked={allMonths} onChange={(e) => setAllMonths(e.target.checked)} />
          {t('All months')}
        </label>
      </div>
      <div className="overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead>
            <tr>
              <th>{t('Bill')}</th>
              <th>{t('Flat')}</th>
              <th>{t('Month')}</th>
              <th className="text-right">{t('Total')}</th>
              <th className="text-right">{t('Balance')}</th>
              <th>{t('Due')}</th>
              <th>{t('Status')}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {bills.data?.items.map((b) => (
              <tr
                key={b.id}
                tabIndex={0}
                className="cursor-pointer hover:bg-slate-50"
                onClick={() => navigate(`/billing/bills/${b.id}`)}
                onKeyDown={(e) => e.key === 'Enter' && navigate(`/billing/bills/${b.id}`)}
              >
                <td className="font-mono text-xs">{b.number}</td>
                <td className="whitespace-nowrap">{b.unitLabel}</td>
                <td className="whitespace-nowrap">{monthLabel(b.period)}</td>
                <td className="text-right">{money(b.total)}</td>
                <td className={`text-right font-medium ${b.balance > 0 ? 'text-slate-900' : 'text-slate-400'}`}>{money(b.balance)}</td>
                <td className={`whitespace-nowrap ${b.overdue ? 'font-medium text-rose-700' : ''}`}>{dateLabel(b.dueDate)}</td>
                <td>
                  <BillStatusBadge status={b.status} overdue={b.overdue} />
                </td>
                <td className="text-right">
                  {b.pdfUrl && (
                    <a
                      className={ui.ghostButton}
                      href={fileUrl(b.pdfUrl)}
                      target="_blank"
                      rel="noreferrer"
                      onClick={(e) => e.stopPropagation()}
                    >
                      PDF
                    </a>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {bills.data?.items.length === 0 && (
          <p className="p-6 text-center text-sm text-slate-500">{t('No bills. Use "Generate bills" to bill this month.')}</p>
        )}
      </div>
      {bills.data && <Pagination page={page} pageSize={20} totalCount={bills.data.totalCount} onPageChange={setPage} />}
    </div>
  )
}

function PaymentsTab({ scope, period }: { scope: Scope; period: string }) {
  const [page, setPage] = useState(1)
  const payments = useQuery({
    queryKey: ['billing-payments', scope, period, page],
    queryFn: () => billingApi.payments(scope, period, page),
  })
  return (
    <div className={`${ui.panel} overflow-hidden`}>
      <p className="border-b border-slate-200 p-4 text-sm text-slate-600">
        {t('Payments received in {{month}}.', { month: monthLabel(period) })}
      </p>
      <div className="overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead>
            <tr>
              <th>{t('Receipt')}</th>
              <th>{t('Date')}</th>
              <th>{t('Flat')}</th>
              <th>{t('Bill')}</th>
              <th>{t('Method')}</th>
              <th className="text-right">{t('Amount')}</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {payments.data?.items.map((p) => (
              <tr key={p.id} className={p.isVoided ? 'text-slate-400 line-through' : ''}>
                <td className="font-mono text-xs">{p.receiptNumber}</td>
                <td className="whitespace-nowrap">{dateLabel(p.paidOn)}</td>
                <td className="whitespace-nowrap">{p.unitLabel}</td>
                <td className="font-mono text-xs">{p.billNumber}</td>
                <td>
                  {methodLabel(p.method)}
                  {p.reference && <span className="block text-xs text-slate-500">{p.reference}</span>}
                </td>
                <td className="text-right font-medium">{money(p.amount)}</td>
                <td className="text-right">
                  {p.receiptUrl && (
                    <a className={ui.ghostButton} href={fileUrl(p.receiptUrl)} target="_blank" rel="noreferrer">
                      {t('Receipt')}
                    </a>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {payments.data?.items.length === 0 && (
          <p className="p-6 text-center text-sm text-slate-500">{t('No payments recorded in this month.')}</p>
        )}
      </div>
      {payments.data && <Pagination page={page} pageSize={20} totalCount={payments.data.totalCount} onPageChange={setPage} />}
    </div>
  )
}

function DuesTab({ scope }: { scope: Scope }) {
  const navigate = useNavigate()
  const dues = useQuery({ queryKey: ['billing-dues', scope], queryFn: () => billingApi.dues(scope) })
  const total = dues.data?.reduce((s, x) => s + x.balance, 0) ?? 0
  return (
    <div className={`${ui.panel} overflow-hidden`}>
      <p className="border-b border-slate-200 p-4 text-sm text-slate-600">
        {t('Flats with unpaid bills: {{count}} · total {{amount}}', { count: dues.data?.length ?? 0, amount: money(total) })}
      </p>
      <table className="w-full text-left text-sm">
        <thead>
          <tr>
            <th>{t('Flat')}</th>
            <th>{t('Unpaid bills')}</th>
            <th>{t('Oldest due date')}</th>
            <th className="text-right">{t('Balance')}</th>
          </tr>
        </thead>
        <tbody>
          {dues.data?.map((d) => (
            <tr key={d.unitId} className="cursor-pointer hover:bg-slate-50" onClick={() => navigate(`/billing?tab=bills`)}>
              <td>{d.unitLabel}</td>
              <td>{d.unpaidBills}</td>
              <td className={d.overdue ? 'font-medium text-rose-700' : ''}>{dateLabel(d.oldestDue)}</td>
              <td className="text-right font-medium">{money(d.balance)}</td>
            </tr>
          ))}
        </tbody>
      </table>
      {dues.data?.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('Nothing outstanding. 🎉')}</p>}
    </div>
  )
}

function SettingsTab({ scope }: { scope: Scope }) {
  const qc = useQueryClient()
  const settings = useQuery({ queryKey: ['billing-settings', scope], queryFn: () => billingApi.settings(scope) })
  const save = useMutation({
    mutationFn: (s: Omit<BillingSettings, 'isConfigured'>) => billingApi.saveSettings(scope, s),
    meta: { successMessage: 'Billing settings saved.' },
    onSuccess: (data) => {
      qc.setQueryData(['billing-settings', scope], data)
      void qc.invalidateQueries({ queryKey: ['billing-preview'] })
    },
  })
  if (!settings.data) return <p className="text-sm text-slate-500">{t('Loading…')}</p>
  const s = settings.data
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault()
    const f = new FormData(e.currentTarget)
    const num = (k: string) => Number(f.get(k) || 0)
    save.mutate({
      ratePerSqFt: num('ratePerSqFt'),
      billingDay: num('billingDay'),
      dueDays: num('dueDays'),
      autoGenerate: f.get('autoGenerate') === 'on',
      lateFeeType: String(f.get('lateFeeType')) as BillingSettings['lateFeeType'],
      lateFeeValue: num('lateFeeValue'),
      lateFeeGraceDays: num('lateFeeGraceDays'),
      reminderDaysBefore: num('reminderDaysBefore'),
      reminderEveryDays: num('reminderEveryDays'),
      paymentInstructions: String(f.get('paymentInstructions') || '') || null,
      societyName: String(f.get('societyName') || '') || null,
      societyAddress: String(f.get('societyAddress') || '') || null,
    })
  }
  const field = (name: string, label: string, value: number, props: { min?: number; max?: number; step?: string; hint?: string } = {}) => (
    <label className="block text-sm font-medium">
      {t(label)}
      <Input
        className="mt-2"
        name={name}
        type="number"
        required
        defaultValue={value}
        min={props.min ?? 0}
        max={props.max}
        step={props.step ?? '1'}
      />
      {props.hint && <span className="mt-1 block text-xs font-normal text-slate-500">{t(props.hint)}</span>}
    </label>
  )
  return (
    <form key={JSON.stringify(s)} onSubmit={submit} className={`${ui.panel} grid max-w-4xl gap-5 p-6 sm:grid-cols-2`}>
      {!s.isConfigured && (
        <p className="rounded-lg bg-indigo-50 p-3 text-sm text-indigo-800 sm:col-span-2">
          {t('Billing is not set up yet for this community. Fill in the rate and save.')}
        </p>
      )}
      {field('ratePerSqFt', 'Rate per sq ft per month (₹)', s.ratePerSqFt, {
        step: '0.01',
        max: 10000,
        hint: 'Each flat pays area × this rate every month.',
      })}
      {field('dueDays', 'Days to pay', s.dueDays, { max: 90, hint: 'Due date = bill date + these days.' })}
      {field('billingDay', 'Billing day of the month', s.billingDay, { min: 1, max: 28 })}
      <label className="flex items-center gap-2 self-end pb-2 text-sm">
        <input type="checkbox" name="autoGenerate" defaultChecked={s.autoGenerate} />
        {t('Generate bills automatically on the billing day')}
      </label>
      <label className="block text-sm font-medium">
        {t('Late fee')}
        <select name="lateFeeType" defaultValue={s.lateFeeType} className={`${ui.select} mt-2`}>
          {lateFeeTypes.map((x) => (
            <option key={x} value={x}>
              {t(x === 'NONE' ? 'No late fee' : x === 'FIXED' ? 'Fixed amount (₹)' : 'Percent of the unpaid amount')}
            </option>
          ))}
        </select>
      </label>
      {field('lateFeeValue', 'Late fee amount / percent', s.lateFeeValue, { step: '0.01', max: 100000 })}
      {field('lateFeeGraceDays', 'Grace days after the due date', s.lateFeeGraceDays, { max: 90 })}
      <div />
      {field('reminderDaysBefore', 'Reminder days before the due date', s.reminderDaysBefore, { max: 30, hint: '0 = no reminder.' })}
      {field('reminderEveryDays', 'While overdue, remind every (days)', s.reminderEveryDays, {
        max: 30,
        hint: '0 = never; at most 6 reminders.',
      })}
      <label className="block text-sm font-medium">
        {t('Society name (printed on bills)')}
        <Input className="mt-2" name="societyName" maxLength={200} defaultValue={s.societyName ?? ''} />
      </label>
      <label className="block text-sm font-medium">
        {t('Society address')}
        <Input className="mt-2" name="societyAddress" maxLength={300} defaultValue={s.societyAddress ?? ''} />
      </label>
      <label className="block text-sm font-medium sm:col-span-2">
        {t('How residents can pay')}
        <textarea
          className={`${ui.textarea} mt-2`}
          name="paymentInstructions"
          maxLength={1000}
          defaultValue={s.paymentInstructions ?? ''}
          placeholder={t('e.g. UPI: society@bank · Bank: A/c 1234, IFSC ABCD0001 · Office 10am–6pm')}
        />
        <span className="mt-1 block text-xs font-normal text-slate-500">{t('Shown on every bill, in the app and in emails.')}</span>
      </label>
      <div className="sm:col-span-2">
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? t('Saving…') : t('Save settings')}
        </Button>
      </div>
    </form>
  )
}
