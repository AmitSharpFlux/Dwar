import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { helpdeskApi, ticketPriorities, type TicketDetail, type TicketStatus, type TicketUpdate } from '../api/helpdeskApi'
import { categoryLabel, formatDateTime, priorityLabel, ticketStatusLabel } from '../helpdeskLabels'
import { OverdueBadge, PriorityBadge, Stars, TicketStatusBadge } from '../components/HelpdeskBadges'
import { AttachmentList, AttachmentPicker } from '../components/AttachmentPicker'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import type { UploadedFile } from '../../../api/files'
import { Button } from '../../../design-system/components/Button'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

/** Buttons for moving a ticket on, in the order staff usually need them. */
const statusActions: Record<string, string> = {
  IN_PROGRESS: 'Start work',
  ON_HOLD: 'Put on hold',
  RESOLVED: 'Mark resolved',
  CLOSED: 'Close',
  CANCELLED: 'Cancel ticket',
}

export default function HelpdeskTicketPage() {
  const { id } = useParams()
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const scope = o && c ? { organizationId: o, communityId: c } : null
  const qc = useQueryClient()
  const { showError, showSuccess } = useToast()
  const key = ['helpdesk-ticket', id, scope]
  const detail = useQuery({ queryKey: key, queryFn: () => helpdeskApi.get(id!, scope!), enabled: !!id && !!scope, refetchInterval: 30_000 })

  // Every action returns the updated ticket: show it straight away.
  const done = (data: TicketDetail, message: string) => {
    qc.setQueryData(key, data)
    void qc.invalidateQueries({ queryKey: ['helpdesk-tickets'] })
    void qc.invalidateQueries({ queryKey: ['helpdesk-summary'] })
    showSuccess(t(message))
  }
  const onError = (e: unknown) => showError(t(getApiErrorMessage(e)))

  if (!scope) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to view its helpdesk.')}</p>
  if (detail.isLoading) return <p className="text-sm text-slate-500">{t('Loading…')}</p>
  if (!detail.data) return <p className="text-sm text-rose-700">{t(getApiErrorMessage(detail.error, 'Ticket not found.'))}</p>
  const { ticket, actions } = detail.data

  return (
    <section className="max-w-6xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/helpdesk">
        {t('← Back to helpdesk')}
      </Link>
      <div className="mt-4 flex flex-wrap items-center gap-2">
        <h1 className="text-2xl font-bold">
          <span className="font-mono text-slate-400">#{ticket.number}</span> {ticket.title}
        </h1>
        <TicketStatusBadge status={ticket.status} />
        <PriorityBadge priority={ticket.priority} />
        {ticket.overdue && <OverdueBadge />}
      </div>
      <p className="mt-1 text-sm text-slate-600">
        {categoryLabel(ticket.category)} · {ticket.isCommonArea ? t(ticket.unitLabel) : ticket.unitLabel} ·{' '}
        {t('Raised by {{name}}', { name: ticket.raisedByName })} · {formatDateTime(ticket.createdAt)}
      </p>

      <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_20rem]">
        <div className="space-y-6">
          <div className={`${ui.panel} p-6`}>
            <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-500">{t('Description')}</h2>
            <p className="mt-2 whitespace-pre-wrap text-slate-800">{detail.data.description}</p>
            <AttachmentList items={detail.data.attachments} />
          </div>

          <div className={`${ui.panel} p-6`}>
            <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-500">{t('Activity')}</h2>
            <ol className="mt-4 space-y-4">
              {detail.data.updates.map((u) => (
                <UpdateItem key={u.id} update={u} />
              ))}
            </ol>
            {actions.canComment && (
              <ReplyForm
                canInternal={actions.canAddInternalNote}
                onSend={(body, internal, files) =>
                  helpdeskApi
                    .comment(ticket.id, scope, body, internal, files)
                    .then((d) => done(d, internal ? 'Note added.' : 'Reply sent.'))
                    .catch((e) => {
                      onError(e)
                      throw e
                    })
                }
              />
            )}
          </div>
        </div>

        <aside className="space-y-6">
          <div className={`${ui.panel} space-y-3 p-5 text-sm`}>
            <Fact label="Assigned to" value={ticket.assignedToName ?? t('Unassigned')} />
            <Fact label="Due" value={formatDateTime(ticket.dueAt)} tone={ticket.overdue ? 'text-rose-700 font-medium' : undefined} />
            {ticket.resolvedAt && <Fact label="Resolved" value={formatDateTime(ticket.resolvedAt)} />}
            {ticket.closedAt && <Fact label="Closed" value={formatDateTime(ticket.closedAt)} />}
            {ticket.reopenCount > 0 && <Fact label="Reopened" value={t('{{count}} times', { count: ticket.reopenCount })} />}
            {ticket.rating != null && (
              <div>
                <p className="text-xs text-slate-500">{t('Resident rating')}</p>
                <Stars rating={ticket.rating} />
                {ticket.ratingComment && <p className="mt-1 text-slate-700">“{ticket.ratingComment}”</p>}
              </div>
            )}
          </div>
          {actions.canAssign && (
            <AssignBox ticketId={ticket.id} current={ticket.assignedTo} scope={scope} onDone={done} onError={onError} />
          )}
          {actions.nextStatuses.length > 0 && (
            <StatusBox ticketId={ticket.id} next={actions.nextStatuses} scope={scope} onDone={done} onError={onError} />
          )}
          {actions.canChangePriority && (
            <div className={`${ui.panel} p-5`}>
              <label className="block text-sm font-medium">
                {t('Priority')}
                <select
                  className={`${ui.select} mt-2`}
                  value={ticket.priority}
                  onChange={(e) =>
                    helpdeskApi
                      .priority(ticket.id, scope, e.target.value)
                      .then((d) => done(d, 'Priority updated.'))
                      .catch(onError)
                  }
                >
                  {ticketPriorities.map((p) => (
                    <option key={p} value={p}>
                      {priorityLabel(p)}
                    </option>
                  ))}
                </select>
              </label>
              <p className="mt-2 text-xs text-slate-500">{t('Target to resolve: urgent 4 h, high 24 h, normal 3 days, low 7 days.')}</p>
            </div>
          )}
        </aside>
      </div>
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

function describe(u: TicketUpdate): string {
  switch (u.kind) {
    case 'CREATED':
      return t('raised the ticket')
    case 'STATUS':
      return t('changed the status from {{from}} to {{to}}', {
        from: ticketStatusLabel(u.fromValue ?? ''),
        to: ticketStatusLabel(u.toValue ?? ''),
      })
    case 'ASSIGNED':
      return u.toValue ? t('assigned the ticket to {{name}}', { name: u.toValue }) : t('removed the assignment')
    case 'PRIORITY':
      return t('changed the priority from {{from}} to {{to}}', {
        from: priorityLabel(u.fromValue ?? ''),
        to: priorityLabel(u.toValue ?? ''),
      })
    case 'RATED':
      return t('rated the work {{rating}} / 5', { rating: u.toValue })
    default:
      return u.isInternal ? t('added an internal note') : t('replied')
  }
}

function UpdateItem({ update: u }: { update: TicketUpdate }) {
  const comment = u.kind === 'COMMENT'
  return (
    <li
      className={
        comment
          ? `rounded-lg border p-4 ${u.isInternal ? 'border-amber-200 bg-amber-50' : u.byStaff ? 'border-indigo-100 bg-indigo-50/40' : 'border-slate-200'}`
          : 'text-sm'
      }
    >
      <p className={comment ? 'text-sm' : 'text-slate-600'}>
        <span className="font-medium text-slate-900">{t(u.authorName)}</span> {describe(u)}
        <span className="ml-2 text-xs text-slate-400">{formatDateTime(u.createdAt)}</span>
        {u.isInternal && (
          <span className="ml-2 rounded bg-amber-200 px-1.5 py-0.5 text-[10px] font-semibold uppercase text-amber-900">
            {t('Staff only')}
          </span>
        )}
      </p>
      {u.body && <p className={`whitespace-pre-wrap ${comment ? 'mt-2 text-slate-800' : 'mt-1 text-slate-700'}`}>{u.body}</p>}
      <AttachmentList items={u.attachments} />
    </li>
  )
}

function ReplyForm({
  canInternal,
  onSend,
}: {
  canInternal: boolean
  onSend: (body: string, internal: boolean, files: string[]) => Promise<void>
}) {
  const [body, setBody] = useState('')
  const [internal, setInternal] = useState(false)
  const [files, setFiles] = useState<UploadedFile[]>([])
  const [sending, setSending] = useState(false)
  const submit = async (e: FormEvent) => {
    e.preventDefault()
    if (!body.trim()) return
    setSending(true)
    try {
      await onSend(
        body.trim(),
        internal,
        files.map((f) => f.id),
      )
      setBody('')
      setFiles([])
      setInternal(false)
    } catch {
      /* error already shown */
    } finally {
      setSending(false)
    }
  }
  return (
    <form onSubmit={submit} className="mt-6 border-t border-slate-200 pt-4">
      <label className="block text-sm font-medium">
        {internal ? t('Internal note (staff only)') : t('Reply to the resident')}
        <textarea
          className={`${ui.textarea} mt-2 ${internal ? 'bg-amber-50' : ''}`}
          maxLength={2000}
          value={body}
          onChange={(e) => setBody(e.target.value)}
          placeholder={internal ? t('Visible only to staff') : t('The resident is notified on their phone')}
        />
      </label>
      <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
        <AttachmentPicker files={files} onChange={setFiles} />
        <div className="flex items-center gap-3">
          {canInternal && (
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input type="checkbox" checked={internal} onChange={(e) => setInternal(e.target.checked)} />
              {t('Internal note')}
            </label>
          )}
          <Button type="submit" disabled={!body.trim() || sending}>
            {sending ? t('Sending…') : internal ? t('Add note') : t('Send reply')}
          </Button>
        </div>
      </div>
    </form>
  )
}

interface BoxProps {
  ticketId: string
  scope: { organizationId: string; communityId: string }
  onDone: (d: TicketDetail, message: string) => void
  onError: (e: unknown) => void
}

function AssignBox({ ticketId, current, scope, onDone, onError }: BoxProps & { current: string | null }) {
  const staff = useQuery({ queryKey: ['helpdesk-staff', scope], queryFn: () => helpdeskApi.staff(scope) })
  const assign = useMutation({
    mutationFn: (userId: string | null) => helpdeskApi.assign(ticketId, scope, userId),
    onSuccess: (d, userId) => onDone(d, userId ? 'Ticket assigned.' : 'Ticket unassigned.'),
    onError,
  })
  return (
    <div className={`${ui.panel} p-5`}>
      <label className="block text-sm font-medium">
        {t('Assign to')}
        <select
          className={`${ui.select} mt-2`}
          value={current ?? ''}
          disabled={assign.isPending || staff.isLoading}
          onChange={(e) => assign.mutate(e.target.value || null)}
        >
          <option value="">{t('Unassigned')}</option>
          {staff.data?.map((s) => (
            <option key={s.userId} value={s.userId}>
              {s.label}
            </option>
          ))}
        </select>
      </label>
      {staff.data?.length === 0 && (
        <p className="mt-2 text-xs text-slate-500">
          {t('Nobody in this community has a role with the "Work Helpdesk Tickets" permission yet.')}
        </p>
      )}
    </div>
  )
}

function StatusBox({ ticketId, next, scope, onDone, onError }: BoxProps & { next: TicketStatus[] }) {
  const [pending, setPending] = useState<TicketStatus | null>(null)
  const [note, setNote] = useState('')
  const change = useMutation({
    mutationFn: ({ status, note }: { status: TicketStatus; note?: string }) => helpdeskApi.status(ticketId, scope, status, note),
    onSuccess: (d) => {
      setPending(null)
      setNote('')
      onDone(d, 'Status updated.')
    },
    onError,
  })
  const needsNote = (s: TicketStatus) => s === 'ON_HOLD' || s === 'CANCELLED'
  return (
    <div className={`${ui.panel} space-y-2 p-5`}>
      <p className="text-sm font-medium">{t('Update status')}</p>
      {pending ? (
        <div className="space-y-2">
          <p className="text-sm text-slate-600">{t('{{status}}: add a note for the resident', { status: ticketStatusLabel(pending) })}</p>
          <textarea className={ui.textarea} value={note} maxLength={2000} onChange={(e) => setNote(e.target.value)} />
          <div className="flex gap-2">
            <Button
              disabled={change.isPending || (needsNote(pending) && !note.trim())}
              onClick={() => change.mutate({ status: pending, note: note.trim() })}
            >
              {t('Save')}
            </Button>
            <Button variant="secondary" onClick={() => setPending(null)}>
              {t('Cancel')}
            </Button>
          </div>
        </div>
      ) : (
        next.map((s) => (
          <Button
            key={s}
            className="w-full"
            variant={s === 'RESOLVED' ? 'primary' : s === 'CANCELLED' ? 'danger' : 'secondary'}
            disabled={change.isPending}
            onClick={() => setPending(s)}
          >
            {t(statusActions[s] ?? s)}
          </Button>
        ))
      )}
    </div>
  )
}
