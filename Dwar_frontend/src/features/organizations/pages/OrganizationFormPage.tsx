import type { FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { organizationApi } from '../api/organizationApi'
import type { OrganizationRequest } from '../types/organization.types'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'
export default function OrganizationFormPage() {
  const { id } = useParams()
  const creating = !id
  const navigate = useNavigate()
  const client = useQueryClient()
  const { showSuccess, showError } = useToast()
  const query = useQuery({ queryKey: ['organization', id], queryFn: () => organizationApi.get(id!), enabled: !creating })
  const save = useMutation({
    mutationFn: (request: OrganizationRequest) => (creating ? organizationApi.create(request) : organizationApi.update(id!, request)),
    onSuccess: async () => {
      showSuccess(creating ? 'Organization created successfully.' : 'Organization updated successfully.')
      await client.invalidateQueries({ queryKey: ['organizations'] })
      navigate('/organizations')
    },
    onError: (e) => showError(getApiErrorMessage(e)),
  })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    save.mutate({
      code: String(form.get('code') ?? ''),
      name: String(form.get('name') ?? ''),
      description: String(form.get('description') ?? '') || null,
    })
  }
  if (!creating && query.isLoading) return <p>{t('Loading organization…')}</p>
  if (!creating && (query.isError || !query.data)) return <p role="alert">{query.error?.message ?? t('Organization not found.')}</p>
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/organizations">
        {t('← Back to organizations')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{creating ? t('Create organization') : t('Edit organization')}</h1>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={submit}>
        <label className="block text-sm font-medium">
          {t('Code')}
          <Input className="mt-2" name="code" required maxLength={50} defaultValue={query.data?.code ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {t('Name')}
          <Input className="mt-2" name="name" required maxLength={200} defaultValue={query.data?.name ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {t('Description')}
          <textarea
            className="mt-2 w-full rounded-lg border border-slate-300 p-3"
            name="description"
            maxLength={1000}
            defaultValue={query.data?.description ?? ''}
          />
        </label>
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? t('Saving…') : t('Save organization')}
        </Button>
      </form>
    </section>
  )
}
