import { useState, type FormEvent } from 'react'
import { useMutation } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router-dom'
import { helpdeskApi, ticketCategories, ticketPriorities, type TicketPriority } from '../api/helpdeskApi'
import { categoryLabel, priorityLabel } from '../helpdeskLabels'
import { AttachmentPicker } from '../components/AttachmentPicker'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import type { UploadedFile } from '../../../api/files'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

/** Staff raise a ticket for a flat (e.g. a resident phoned the office) or for a common area. */
export default function HelpdeskNewTicketPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const navigate = useNavigate()
  const [commonArea, setCommonArea] = useState(false)
  const [unitId, setUnitId] = useState<string | null>(null)
  const [category, setCategory] = useState<string>('PLUMBING')
  const [priority, setPriority] = useState<TicketPriority>('NORMAL')
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [files, setFiles] = useState<UploadedFile[]>([])
  const create = useMutation({
    mutationFn: () =>
      helpdeskApi.create({
        organizationId: o!,
        communityId: c!,
        unitId: unitId ?? undefined,
        isCommonArea: commonArea,
        category,
        priority,
        title: title.trim(),
        description: description.trim(),
        attachmentFileIds: files.map((f) => f.id),
      }),
    meta: { successMessage: 'Ticket raised.' },
    onSuccess: (d) => navigate(`/helpdesk/${d.ticket.id}`, { replace: true }),
  })
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to view its helpdesk.')}</p>
  const submit = (e: FormEvent) => {
    e.preventDefault()
    create.mutate()
  }
  const valid = title.trim().length >= 3 && description.trim().length >= 3 && (commonArea || unitId)
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/helpdesk">
        {t('← Back to helpdesk')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{t('New ticket')}</h1>
      <form onSubmit={submit} className={`${ui.panel} mt-6 grid gap-5 p-6 sm:grid-cols-2`}>
        <label className="flex items-center gap-2 text-sm sm:col-span-2">
          <input type="checkbox" checked={commonArea} onChange={(e) => setCommonArea(e.target.checked)} />
          {t('Common area (lift, garden, parking, corridor…)')}
        </label>
        <div className="sm:col-span-2">
          <span className="mb-1 block text-sm font-medium text-slate-700">{commonArea ? t('Flat (optional)') : t('Flat')}</span>
          <SearchableDropdown
            dropdownKey={`units:${o}:${c}`}
            value={unitId}
            onChange={(v) => setUnitId((v as string | null) ?? null)}
            placeholder={t('Search flat')}
          />
        </div>
        <label className="block text-sm font-medium">
          {t('Category')}
          <select className={`${ui.select} mt-2`} value={category} onChange={(e) => setCategory(e.target.value)}>
            {ticketCategories.map((x) => (
              <option key={x} value={x}>
                {categoryLabel(x)}
              </option>
            ))}
          </select>
        </label>
        <label className="block text-sm font-medium">
          {t('Priority')}
          <select className={`${ui.select} mt-2`} value={priority} onChange={(e) => setPriority(e.target.value as TicketPriority)}>
            {ticketPriorities.map((x) => (
              <option key={x} value={x}>
                {priorityLabel(x)}
              </option>
            ))}
          </select>
        </label>
        <label className="block text-sm font-medium sm:col-span-2">
          {t('Title')}
          <Input className="mt-2" required minLength={3} maxLength={150} value={title} onChange={(e) => setTitle(e.target.value)} />
        </label>
        <label className="block text-sm font-medium sm:col-span-2">
          {t('Description')}
          <textarea
            className={`${ui.textarea} mt-2`}
            required
            minLength={3}
            maxLength={2000}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </label>
        <div className="sm:col-span-2">
          <AttachmentPicker files={files} onChange={setFiles} />
        </div>
        <div className="sm:col-span-2">
          <Button type="submit" disabled={!valid || create.isPending}>
            {create.isPending ? t('Saving…') : t('Raise ticket')}
          </Button>
        </div>
      </form>
    </section>
  )
}
