import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { billingApi, paymentMethods, type BillDetail, type PaymentMethod, type Scope } from '../api/billingApi'
import { dateLabel, methodLabel, money, monthLabel, todayIso } from '../billingLabels'
import { BillStatusBadge } from '../components/BillStatusBadge'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { fileUrl } from '../../../api/files'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

/** One bill: lines, payments, and (for managers) record payment, cancel, waive late fee. */
export default function BillPage() {
  const { id } = useParams()
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const canManage = useAuthStore((s) => s.hasPermission)(permissions.billingManage)
  const scope = o && c ? { organizationId: o, communityId: c } : null
  const qc = useQueryClient()
  const { showError, showSuccess } = useToast()
  const key = ['billing-bill', id, scope]
  const detail = useQuery({ queryKey: key, queryFn: () => billingApi.bill(id!, scope!), enabled: !!id && !!scope })
  const [reasonFor, setReasonFor] = useState<{ kind: 'cancel' } | { kind: 'void'; paymentId: string } | null>(null)

  const done = (d: BillDetail, message: string) => {
    qc.setQueryData(key, d)
    for (const k of ['billing-bills', 'billing-summary', 'billing-dues', 'billing-payments']) void qc.invalidateQueries({ queryKey: [k] })
    showSuccess(t(message))
  }
  const onError = (e: unknown) => {
    showError(t(getApiErrorMessage(e)))
  }

  if (!scope) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to view its billing.')}</p>
  if (detail.isLoading) return <p className="text-sm text-slate-500">{t('Loading…')}</p>
  if (!detail.data) return <p className="text-sm text-rose-700">{t(getApiErrorMessage(detail.error, 'Bill not found.'))}</p>
  const { bill, lines, payments } = detail.data
  const unpaid = bill.status === 'ISSUED' || bill.status === 'PARTIALLY_PAID'

  return (
    <section className="max-w-5xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/billing">
        {t('← Back to billing')}
      </Link>
      <div className="mt-4 flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">
          {bill.unitLabel} · {monthLabel(bill.period)}
        </h1>
        <BillStatusBadge status={bill.status} overdue={bill.overdue} />
      </div>
      <p className="mt-1 font-mono text-sm text-slate-500">{bill.number}</p>

      <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_20rem]">
        <div className="space-y-6">
          <div className={`${ui.panel} overflow-hidden`}>
            <table className="w-full text-left text-sm">
              <thead>
                <tr>
                  <th>{t('Description')}</th>
                  <th className="text-right">{t('Amount')}</th>
                </tr>
              </thead>
              <tbody>
                {lines.map((l, i) => (
                  <tr key={i}>
                    <td>
                      {l.description}
                      {l.kind === 'LATE_FEE' && (
                        <span className="ml-2 rounded bg-rose-50 px-1.5 text-xs text-rose-700">{t('Late fee')}</span>
                      )}
                    </td>
                    <td className="text-right">{money(l.amount)}</td>
                  </tr>
                ))}
                <tr className="font-semibold">
                  <td>{t('Total')}</td>
                  <td className="text-right">{money(bill.total)}</td>
                </tr>
                <tr>
                  <td>{t('Paid')}</td>
                  <td className="text-right">{money(bill.amountPaid)}</td>
                </tr>
                <tr className="text-base font-bold">
                  <td>{t('Balance due')}</td>
                  <td className="text-right">{money(bill.balance)}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <div className={`${ui.panel} overflow-hidden`}>
            <h2 className="border-b border-slate-200 p-4 text-sm font-semibold uppercase tracking-wide text-slate-500">{t('Payments')}</h2>
            {payments.length === 0 ? (
              <p className="p-4 text-sm text-slate-500">{t('No payments yet.')}</p>
            ) : (
              <table className="w-full text-left text-sm">
                <tbody>
                  {payments.map((p) => (
                    <tr key={p.id} className={p.isVoided ? 'text-slate-400' : ''}>
                      <td className="font-mono text-xs">{p.receiptNumber}</td>
                      <td>{dateLabel(p.paidOn)}</td>
                      <td>
                        {methodLabel(p.method)}
                        {p.reference && <span className="block text-xs text-slate-500">{p.reference}</span>}
                        {p.isVoided && (
                          <span className="block text-xs text-rose-600">{t('Cancelled: {{reason}}', { reason: p.voidReason })}</span>
                        )}
                      </td>
                      <td className={`text-right font-medium ${p.isVoided ? 'line-through' : ''}`}>{money(p.amount)}</td>
                      <td className="text-right">
                        <div className="flex justify-end gap-1">
                          {p.receiptUrl && (
                            <a className={ui.ghostButton} href={fileUrl(p.receiptUrl)} target="_blank" rel="noreferrer">
                              {t('Receipt')}
                            </a>
                          )}
                          {canManage && !p.isVoided && (
                            <Button variant="ghost" onClick={() => setReasonFor({ kind: 'void', paymentId: p.id })}>
                              {t('Cancel payment')}
                            </Button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
          {detail.data.cancelReason && (
            <p className="rounded-lg bg-slate-100 p-4 text-sm text-slate-700">
              {t('Bill cancelled: {{reason}}', { reason: detail.data.cancelReason })}
            </p>
          )}
        </div>

        <aside className="space-y-6">
          <div className={`${ui.panel} space-y-2 p-5 text-sm`}>
            <Fact label="Bill date" value={dateLabel(bill.billDate)} />
            <Fact label="Due date" value={dateLabel(bill.dueDate)} tone={bill.overdue ? 'font-medium text-rose-700' : undefined} />
            <Fact label="Area" value={`${bill.areaSqFt} sq ft`} />
            <Fact label="Rate" value={`${money(bill.ratePerSqFt)} / sq ft`} />
            {bill.paidOn && <Fact label="Paid on" value={dateLabel(bill.paidOn)} />}
            {bill.pdfUrl && (
              <a className={`${ui.secondaryButton} mt-2 w-full`} href={fileUrl(bill.pdfUrl)} target="_blank" rel="noreferrer">
                {t('Download bill (PDF)')}
              </a>
            )}
          </div>
          {canManage && unpaid && <PaymentForm billId={bill.id} balance={bill.balance} scope={scope} onDone={done} onError={onError} />}
          {canManage && bill.lateFeeApplied && bill.status !== 'CANCELLED' && (
            <Button
              variant="secondary"
              className="w-full"
              onClick={() =>
                billingApi
                  .waiveLateFee(bill.id, scope)
                  .then((d) => done(d, 'Late fee waived.'))
                  .catch(onError)
              }
            >
              {t('Waive late fee')}
            </Button>
          )}
          {canManage && bill.status !== 'CANCELLED' && bill.amountPaid === 0 && (
            <Button variant="danger" className="w-full" onClick={() => setReasonFor({ kind: 'cancel' })}>
              {t('Cancel bill')}
            </Button>
          )}
        </aside>
      </div>

      {reasonFor && (
        <ReasonDialog
          title={reasonFor.kind === 'cancel' ? t('Cancel this bill?') : t('Cancel this payment?')}
          hint={
            reasonFor.kind === 'cancel'
              ? t('The flat will owe nothing for this bill. You can generate it again later.')
              : t('Use this for a bounced cheque or a payment recorded by mistake. The receipt is marked cancelled.')
          }
          onClose={() => setReasonFor(null)}
          onConfirm={(reason) =>
            (reasonFor.kind === 'cancel'
              ? billingApi.cancel(bill.id, scope, reason)
              : billingApi.voidPayment(reasonFor.paymentId, scope, reason)
            )
              .then((d) => {
                done(d, reasonFor.kind === 'cancel' ? 'Bill cancelled.' : 'Payment cancelled.')
                setReasonFor(null)
              })
              .catch(onError)
          }
        />
      )}
    </section>
  )
}

function Fact({ label, value, tone }: { label: string; value: string; tone?: string }) {
  return (
    <div className="flex justify-between gap-3">
      <span className="text-slate-500">{t(label)}</span>
      <span className={`text-right ${tone ?? 'text-slate-900'}`}>{value}</span>
    </div>
  )
}

function PaymentForm({
  billId,
  balance,
  scope,
  onDone,
  onError,
}: {
  billId: string
  balance: number
  scope: Scope
  onDone: (d: BillDetail, m: string) => void
  onError: (e: unknown) => void
}) {
  const [amount, setAmount] = useState(String(balance))
  const [method, setMethod] = useState<PaymentMethod>('UPI')
  const [paidOn, setPaidOn] = useState(todayIso())
  const [reference, setReference] = useState('')
  const [note, setNote] = useState('')
  const pay = useMutation({
    mutationFn: () =>
      billingApi.pay(billId, scope, { amount: Number(amount), method, paidOn, reference: reference.trim(), note: note.trim() }),
    onSuccess: (d) => {
      onDone(d, 'Payment recorded.')
      setReference('')
      setNote('')
      setAmount(String(d.bill.balance))
    },
    onError,
  })
  const needsReference = method === 'UPI' || method === 'CHEQUE' || method === 'BANK_TRANSFER'
  const submit = (e: FormEvent) => {
    e.preventDefault()
    pay.mutate()
  }
  return (
    <form onSubmit={submit} className={`${ui.panel} space-y-3 p-5`}>
      <h2 className="font-semibold">{t('Record payment')}</h2>
      <label className="block text-sm font-medium">
        {t('Amount (₹)')}
        <Input
          className="mt-1"
          type="number"
          min={0.01}
          max={balance}
          step="0.01"
          required
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
        />
      </label>
      <label className="block text-sm font-medium">
        {t('Method')}
        <select className={`${ui.select} mt-1`} value={method} onChange={(e) => setMethod(e.target.value as PaymentMethod)}>
          {paymentMethods.map((m) => (
            <option key={m} value={m}>
              {methodLabel(m)}
            </option>
          ))}
        </select>
      </label>
      <label className="block text-sm font-medium">
        {t('Paid on')}
        <Input className="mt-1" type="date" max={todayIso()} required value={paidOn} onChange={(e) => setPaidOn(e.target.value)} />
      </label>
      <label className="block text-sm font-medium">
        {needsReference ? t('Reference (UTR / cheque no.)') : t('Reference (optional)')}
        <Input
          className="mt-1"
          maxLength={100}
          required={needsReference}
          value={reference}
          onChange={(e) => setReference(e.target.value)}
        />
      </label>
      <label className="block text-sm font-medium">
        {t('Note (optional)')}
        <Input className="mt-1" maxLength={500} value={note} onChange={(e) => setNote(e.target.value)} />
      </label>
      <Button type="submit" className="w-full" disabled={pay.isPending || !(Number(amount) > 0)}>
        {pay.isPending ? t('Saving…') : t('Record payment')}
      </Button>
      <p className="text-xs text-slate-500">{t('The resident gets a receipt (PDF) by email and in the app.')}</p>
    </form>
  )
}

function ReasonDialog({
  title,
  hint,
  onClose,
  onConfirm,
}: {
  title: string
  hint: string
  onClose: () => void
  onConfirm: (reason: string) => Promise<void>
}) {
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  return (
    <div className="fixed inset-0 z-40 grid place-items-center bg-slate-900/40 p-4" role="dialog" aria-modal="true">
      <div className={`${ui.panel} w-full max-w-md space-y-3 p-6`}>
        <h2 className="text-lg font-semibold">{title}</h2>
        <p className="text-sm text-slate-600">{hint}</p>
        <label className="block text-sm font-medium">
          {t('Reason')}
          <textarea className={`${ui.textarea} mt-1`} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} />
        </label>
        <div className="flex justify-end gap-2">
          <Button variant="secondary" onClick={onClose}>
            {t('Keep it')}
          </Button>
          <Button
            variant="danger"
            disabled={reason.trim().length < 3 || busy}
            onClick={async () => {
              setBusy(true)
              await onConfirm(reason.trim()).finally(() => setBusy(false))
            }}
          >
            {t('Confirm')}
          </Button>
        </div>
      </div>
    </div>
  )
}
