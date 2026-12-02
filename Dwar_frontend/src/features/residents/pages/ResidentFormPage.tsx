import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { residentApi } from '../api/residentApi'
import type { ResidentRequest } from '../types/resident.types'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { getDropdownItemsByIds } from '../../../components/common/SearchableDropdown/dropdownApi'
import { Input } from '../../../design-system/components/Input'
import { Button } from '../../../design-system/components/Button'
import { ui } from '../../../design-system/tokens'
import { useToast } from '../../../components/common/Toast/useToast'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { getApiErrorMessage } from '../../../api/apiClient'
import { phoneRule } from '../../../validation/rules'
import { t } from '../../../i18n'
import { ApprovalBadge } from '../../../components/common/InactiveRecords/InactiveRecords'
import { ResidentDocumentsPanel } from '../../../components/common/Files/ResidentDocumentsPanel'

type UpdateRequest = Omit<ResidentRequest, 'organizationId' | 'communityId' | 'userId'>
const transitionMessages: Record<string, string> = {
  approve: 'Resident approved.',
  reject: 'Resident rejected.',
  resubmit: 'Registration resubmitted.',
  deactivate: 'Resident deactivated.',
  reactivate: 'Resident reactivated.',
}

export default function ResidentFormPage() {
  const { id } = useParams()
  const creating = !id
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const has = useAuthStore((s) => s.hasPermission)
  const nav = useNavigate()
  const toast = useToast()
  const confirm = useConfirm()
  const qc = useQueryClient()
  const [userId, setUser] = useState<string | null>(null)
  const [type, setType] = useState<string | null>(null)
  const [unit, setUnit] = useState<string | null>(null)
  const [relationship, setRelationship] = useState<string | null>(null)
  const [reason, setReason] = useState('')
  const [assignVersion, setAssignVersion] = useState(0)
  const onError = (e: unknown) => toast.showError(getApiErrorMessage(e))
  const q = useQuery({ queryKey: ['resident', id], queryFn: () => residentApi.get(id!, o!, c!), enabled: !!id && !!o && !!c })
  const assignments = useQuery({
    queryKey: ['resident-assignments', id],
    queryFn: () => residentApi.assignments(id!, o!, c!),
    enabled: !!id && !!o && !!c,
  })
  // Unit numbers for display (assignments only carry the unit id).
  const assignedUnitIds = [...new Set(assignments.data?.map((a) => a.unitId) ?? [])]
  const unitLabels = useQuery({
    meta: { silent: true },
    queryKey: ['resident-unit-labels', o, c, assignedUnitIds.join(',')],
    queryFn: () => getDropdownItemsByIds(`units:${o}:${c}`, assignedUnitIds),
    enabled: assignedUnitIds.length > 0 && !!o && !!c && has(permissions.unitsView),
  })
  const unitLabel = (unitId: string) => unitLabels.data?.items.find((x) => x.value === unitId)?.label ?? unitId
  const save = useMutation({
    mutationFn: (r: ResidentRequest | UpdateRequest) =>
      creating ? residentApi.create(r as ResidentRequest) : residentApi.update(id!, o!, c!, r as UpdateRequest),
    onSuccess: async () => {
      toast.showSuccess(creating ? 'Resident registered successfully.' : 'Resident updated successfully.')
      await qc.invalidateQueries({ queryKey: ['residents'] })
      await qc.invalidateQueries({ queryKey: ['resident', id] })
      nav('/residents')
    },
    onError,
  })
  const transition = useMutation({
    mutationFn: (a: string) => residentApi.transition(id!, o!, c!, a, a === 'reject' ? reason.trim() : undefined),
    onSuccess: async (_, a) => {
      toast.showSuccess(transitionMessages[a] ?? 'Resident updated.')
      setReason('')
      await qc.invalidateQueries({ queryKey: ['resident', id] })
      await qc.invalidateQueries({ queryKey: ['residents'] })
    },
    onError,
  })
  const assign = useMutation({
    mutationFn: () =>
      residentApi.assign(id!, o!, c!, {
        unitId: unit!,
        relationshipTypeId: relationship!,
        isPrimaryContact: false,
        startDate: new Date().toISOString().slice(0, 10),
        endDate: null,
      }),
    onSuccess: async () => {
      toast.showSuccess(t('Unit assigned.'))
      setUnit(null)
      setRelationship(null)
      setAssignVersion((v) => v + 1)
      await qc.invalidateQueries({ queryKey: ['resident-assignments', id] })
    },
    onError,
  })
  const remove = useMutation({
    mutationFn: (assignmentId: string) => residentApi.removeAssignment(id!, assignmentId, o!, c!),
    onSuccess: async () => {
      toast.showSuccess(t('Unit assignment removed.'))
      await qc.invalidateQueries({ queryKey: ['resident-assignments', id] })
    },
    onError,
  })
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community.')}</p>
  if (!creating && q.isLoading) return <p className="text-sm text-slate-600">{t('Loading resident…')}</p>
  if (!creating && (q.isError || !q.data))
    return (
      <p role="alert" className="text-sm text-rose-600">
        {q.error?.message ?? t('Resident not found.')}
      </p>
    )
  const residentType = type ?? q.data?.residentTypeId ?? null
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    if (!residentType) {
      toast.showError(t('Select a resident type.'))
      return
    }
    const f = new FormData(e.currentTarget)
    const base = {
      firstName: String(f.get('firstName')),
      lastName: String(f.get('lastName')),
      email: String(f.get('email')) || null,
      phone: String(f.get('phone')) || null,
      residentTypeId: residentType,
    }
    save.mutate(creating ? { ...base, organizationId: o!, communityId: c!, userId } : base)
  }
  function reject() {
    if (!reason.trim()) {
      toast.showError(t('Enter a rejection reason.'))
      return
    }
    transition.mutate('reject')
  }
  async function deactivate() {
    if (
      await confirm({
        title: t('Deactivate resident?'),
        message: t('Are you sure you want to deactivate {{firstName}} {{lastName}}?', {
          firstName: q.data?.firstName,
          lastName: q.data?.lastName,
        }),
        confirmLabel: t('Deactivate'),
        variant: 'danger',
      })
    )
      transition.mutate('deactivate')
  }
  async function removeAssignment(assignmentId: string, unitId: string) {
    if (
      await confirm({
        title: t('Remove unit assignment?'),
        message: t('Remove unit {{unitLabel}} from this resident?', { unitLabel: unitLabel(unitId) }),
        confirmLabel: t('Remove'),
        variant: 'danger',
      })
    )
      remove.mutate(assignmentId)
  }
  const status = q.data?.approvalStatus
  return (
    <section className="max-w-4xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/residents">
        {t('← Back to residents')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{creating ? t('Register resident') : `${q.data!.firstName} ${q.data!.lastName}`}</h1>
      <form className={`${ui.panel} mt-6 grid gap-5 p-6 sm:grid-cols-2`} onSubmit={submit}>
        {creating && (
          <label className="block text-sm font-medium sm:col-span-2">
            {t('Identity user (optional)')}
            <div className="mt-2">
              <SearchableDropdown
                dropdownKey="users"
                value={userId}
                onChange={(v) => setUser(typeof v === 'string' ? v : null)}
                placeholder={t('Link an existing user account')}
              />
            </div>
          </label>
        )}
        <label className="block text-sm font-medium">
          {t('First name')}
          <Input className="mt-2" name="firstName" required maxLength={100} defaultValue={q.data?.firstName} />
        </label>
        <label className="block text-sm font-medium">
          {t('Last name')}
          <Input className="mt-2" name="lastName" required maxLength={100} defaultValue={q.data?.lastName} />
        </label>
        <label className="block text-sm font-medium">
          {t('Email')}
          <Input className="mt-2" name="email" type="email" maxLength={256} defaultValue={q.data?.email ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {t('Phone')}
          <Input
            className="mt-2"
            name="phone"
            type="tel"
            pattern={phoneRule.pattern}
            title={t(phoneRule.title)}
            placeholder="+919876543210"
            defaultValue={q.data?.phone ?? ''}
          />
        </label>
        <label className="block text-sm font-medium">
          {t('Resident type')}
          <div className="mt-2">
            <SearchableDropdown
              dropdownKey="resident-type"
              value={residentType}
              onChange={(v) => setType(typeof v === 'string' ? v : null)}
              placeholder={t('Select resident type')}
            />
          </div>
        </label>
        <div className="flex items-end">
          <Button type="submit" disabled={save.isPending}>
            {save.isPending ? t('Saving…') : creating ? t('Register resident') : t('Save resident')}
          </Button>
        </div>
      </form>
      {!creating && q.data && o && c && (
        <div className="mt-6">
          <ResidentDocumentsPanel
            residentId={q.data.id}
            organizationId={o}
            communityId={c}
            name={q.data.firstName}
            canEdit={has(permissions.residentsUpdate)}
          />
        </div>
      )}
      {!creating && q.data && (
        <div className={`${ui.panel} mt-6 space-y-4 p-6`}>
          <h2 className="flex items-center gap-2 font-semibold">
            {t('Approval status')} <ApprovalBadge status={status} />
          </h2>
          <div className="flex flex-wrap items-center gap-3">
            {has(permissions.residentsApprove) && status === 'PENDING' && (
              <Button disabled={transition.isPending} onClick={() => transition.mutate('approve')}>
                {t('Approve')}
              </Button>
            )}
            {has(permissions.residentsReject) && status === 'PENDING' && (
              <>
                <Input
                  className="max-w-sm"
                  aria-label={t('Rejection reason')}
                  placeholder={t('Rejection reason')}
                  maxLength={500}
                  value={reason}
                  onChange={(e) => setReason(e.target.value)}
                />
                <Button variant="danger" disabled={transition.isPending || !reason.trim()} onClick={reject}>
                  {t('Reject')}
                </Button>
              </>
            )}
            {has(permissions.residentsResubmit) && status === 'REJECTED' && (
              <Button disabled={transition.isPending} onClick={() => transition.mutate('resubmit')}>
                {t('Resubmit')}
              </Button>
            )}
            {has(permissions.residentsDeactivate) && status === 'APPROVED' && (
              <Button variant="danger" disabled={transition.isPending} onClick={() => void deactivate()}>
                {t('Deactivate')}
              </Button>
            )}
            {has(permissions.residentsReactivate) && status === 'INACTIVE' && (
              <Button disabled={transition.isPending} onClick={() => transition.mutate('reactivate')}>
                {t('Reactivate')}
              </Button>
            )}
          </div>
        </div>
      )}
      {!creating && has(permissions.residentsAssignUnit) && (
        <div className={`${ui.panel} mt-6 space-y-4 p-6`}>
          <h2 className="font-semibold">{t('Unit assignments')}</h2>
          <div className="grid gap-3 sm:grid-cols-[1fr_1fr_auto]" key={assignVersion}>
            <SearchableDropdown
              dropdownKey={`units:${o}:${c}`}
              value={unit}
              onChange={(v) => setUnit(typeof v === 'string' ? v : null)}
              placeholder={t('Search unit')}
            />
            <SearchableDropdown
              dropdownKey="resident-relationship"
              value={relationship}
              onChange={(v) => setRelationship(typeof v === 'string' ? v : null)}
              placeholder={t('Relationship')}
            />
            <Button disabled={!unit || !relationship || assign.isPending} onClick={() => assign.mutate()}>
              {t('Assign unit')}
            </Button>
          </div>
          <div className="space-y-2">
            {assignments.data?.map((a) => (
              <div key={a.id} className="flex items-center justify-between gap-3 rounded-lg border border-slate-200 px-3 py-2 text-sm">
                <span>
                  {t('Unit')} {unitLabel(a.unitId)}
                  {a.isPrimaryContact ? t(' · primary contact') : ''}
                </span>
                {has(permissions.residentsRemoveUnit) && (
                  <Button variant="secondary" disabled={remove.isPending} onClick={() => void removeAssignment(a.id, a.unitId)}>
                    {t('Remove')}
                  </Button>
                )}
              </div>
            ))}
            {assignments.data?.length === 0 && <p className="text-sm text-slate-600">{t('No units assigned.')}</p>}
          </div>
        </div>
      )}
    </section>
  )
}
