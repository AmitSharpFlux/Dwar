import { type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { buildingApi } from '../api/buildingApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { Input } from '../../../design-system/components/Input'
import { Button } from '../../../design-system/components/Button'
import { ui } from '../../../design-system/tokens'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { t } from '../../../i18n'

export default function BuildingFormPage() {
  const { id } = useParams()
  const creating = !id
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const nav = useNavigate()
  const queryClient = useQueryClient()
  const toast = useToast()
  const q = useQuery({ queryKey: ['building', id], queryFn: () => buildingApi.get(id!, o!, c!), enabled: !!id && !!o && !!c })
  const save = useMutation({
    mutationFn: (r: { organizationId: string; communityId: string; code: string; name: string }) =>
      id ? buildingApi.update(id, r) : buildingApi.create(r),
    onSuccess: async () => {
      toast.showSuccess(creating ? 'Building created successfully.' : 'Building updated successfully.')
      await queryClient.invalidateQueries({ queryKey: ['buildings'] })
      await queryClient.invalidateQueries({ queryKey: ['building', id] })
      nav('/buildings')
    },
    onError: (e) => toast.showError(getApiErrorMessage(e)),
  })
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community.')}</p>
  if (!creating && q.isLoading) return <p className="text-sm text-slate-600">{t('Loading building…')}</p>
  if (!creating && (q.isError || !q.data))
    return (
      <p role="alert" className="text-sm text-rose-600">
        {q.error?.message ?? t('Building not found.')}
      </p>
    )
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const f = new FormData(e.currentTarget)
    save.mutate({ organizationId: o!, communityId: c!, code: String(f.get('code')), name: String(f.get('name')) })
  }
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/buildings">
        {t('← Back to buildings')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{creating ? t('Create building') : t('Edit building')}</h1>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={submit}>
        <label className="block text-sm font-medium">
          {t('Code')}
          <Input className="mt-2" name="code" required maxLength={50} defaultValue={q.data?.code} />
        </label>
        <label className="block text-sm font-medium">
          {t('Name')}
          <Input className="mt-2" name="name" required maxLength={200} defaultValue={q.data?.name} />
        </label>
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? t('Saving…') : t('Save building')}
        </Button>
      </form>
    </section>
  )
}
