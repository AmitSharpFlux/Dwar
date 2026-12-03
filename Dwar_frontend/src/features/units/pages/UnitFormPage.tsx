import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { unitApi } from '../api/unitApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { Input } from '../../../design-system/components/Input'
import { Button } from '../../../design-system/components/Button'
import { ui } from '../../../design-system/tokens'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { t as tr } from '../../../i18n'

export default function UnitFormPage() {
  const { id } = useParams()
  const creating = !id
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const nav = useNavigate()
  const queryClient = useQueryClient()
  const toast = useToast()
  const q = useQuery({ queryKey: ['unit', id], queryFn: () => unitApi.get(id!, o!, c!), enabled: !!id && !!o && !!c })
  const [building, setBuilding] = useState<string | null>(null)
  const [type, setType] = useState<string | null>(null)
  const [occupancy, setOccupancy] = useState<string | null>(null)
  const save = useMutation({
    mutationFn: (r: Parameters<typeof unitApi.create>[0]) => (id ? unitApi.update(id, r) : unitApi.create(r)),
    onSuccess: async () => {
      toast.showSuccess(creating ? 'Unit created successfully.' : 'Unit updated successfully.')
      await queryClient.invalidateQueries({ queryKey: ['units'] })
      await queryClient.invalidateQueries({ queryKey: ['unit', id] })
      nav('/units')
    },
    onError: (e) => toast.showError(getApiErrorMessage(e)),
  })
  if (!o || !c) return <p className="text-sm text-slate-600">{tr('Select an Organization and Community.')}</p>
  if (!creating && q.isLoading) return <p className="text-sm text-slate-600">{tr('Loading unit…')}</p>
  if (!creating && (q.isError || !q.data))
    return (
      <p role="alert" className="text-sm text-rose-600">
        {q.error?.message ?? tr('Unit not found.')}
      </p>
    )
  const b = building ?? q.data?.buildingId ?? null
  const t = type ?? q.data?.unitTypeId ?? null
  const oc = occupancy ?? q.data?.occupancyStatusId ?? null
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const message =
      !t && !oc ? 'Select Unit type and Occupancy status.' : !t ? 'Select Unit type.' : !oc ? 'Select Occupancy status.' : null
    if (message) {
      toast.showError(message)
      return
    }
    const f = new FormData(e.currentTarget)
    save.mutate({
      organizationId: o!,
      communityId: c!,
      buildingId: b,
      unitNumber: String(f.get('unitNumber')),
      floorNumber: String(f.get('floorNumber')) || null,
      areaSqFt: f.get('areaSqFt') ? Number(f.get('areaSqFt')) : null,
      unitTypeId: t!,
      occupancyStatusId: oc!,
    })
  }
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/units">
        {tr('← Back to units')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{creating ? tr('Create unit') : tr('Edit unit')}</h1>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={submit}>
        <label className="block text-sm font-medium">
          {tr('Building (optional)')}
          <div className="mt-2">
            <SearchableDropdown
              dropdownKey={`buildings:${o}:${c}`}
              value={b}
              onChange={(v) => setBuilding(typeof v === 'string' ? v : null)}
              placeholder={tr('Standalone or search building')}
            />
          </div>
        </label>
        <label className="block text-sm font-medium">
          {tr('Unit number')}
          <Input className="mt-2" name="unitNumber" required maxLength={30} defaultValue={q.data?.unitNumber} />
        </label>
        <label className="block text-sm font-medium">
          {tr('Floor')}
          <Input className="mt-2" name="floorNumber" maxLength={20} defaultValue={q.data?.floorNumber ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {tr('Area (sq ft)')}
          <Input
            className="mt-2"
            name="areaSqFt"
            type="number"
            min={1}
            max={1000000}
            step="0.01"
            inputMode="decimal"
            defaultValue={q.data?.areaSqFt ?? ''}
          />
          <span className="mt-1 block text-xs font-normal text-slate-500">{tr('Used for maintenance bills (area × rate per sq ft).')}</span>
        </label>
        <label className="block text-sm font-medium">
          {tr('Unit type')}
          <div className="mt-2">
            <SearchableDropdown
              dropdownKey="unit-type"
              value={t}
              onChange={(v) => setType(typeof v === 'string' ? v : null)}
              placeholder={tr('Select unit type')}
            />
          </div>
        </label>
        <label className="block text-sm font-medium">
          {tr('Occupancy status')}
          <div className="mt-2">
            <SearchableDropdown
              dropdownKey="occupancy-status"
              value={oc}
              onChange={(v) => setOccupancy(typeof v === 'string' ? v : null)}
              placeholder={tr('Select occupancy status')}
            />
          </div>
        </label>
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? tr('Saving…') : tr('Save unit')}
        </Button>
      </form>
    </section>
  )
}
