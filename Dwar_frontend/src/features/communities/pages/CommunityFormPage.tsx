import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { communityApi } from '../api/communityApi'
import type { CommunityRequest } from '../types/community.types'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'
export default function CommunityFormPage() {
  const { id } = useParams()
  const creating = !id
  const navigate = useNavigate()
  const client = useQueryClient()
  const { showSuccess, showError } = useToast()
  const query = useQuery({ queryKey: ['community', id], queryFn: () => communityApi.get(id!), enabled: !creating })
  const [organizationId, setOrganizationId] = useState<string | null>(null)
  const selectedOrganization = organizationId ?? query.data?.organizationId ?? null
  const save = useMutation({
    mutationFn: (request: CommunityRequest) => (creating ? communityApi.create(request) : communityApi.update(id!, request)),
    onSuccess: async () => {
      showSuccess(creating ? 'Community created successfully.' : 'Community updated successfully.')
      await client.invalidateQueries({ queryKey: ['communities'] })
      navigate('/communities')
    },
    onError: (e) => showError(getApiErrorMessage(e)),
  })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    if (!selectedOrganization) {
      showError(t('Select an organization.'))
      return
    }
    save.mutate({
      organizationId: selectedOrganization,
      code: String(form.get('code') ?? ''),
      name: String(form.get('name') ?? ''),
      description: String(form.get('description') ?? '') || null,
    })
  }
  if (!creating && query.isLoading) return <p>{t('Loading community…')}</p>
  if (!creating && (query.isError || !query.data)) return <p role="alert">{query.error?.message ?? t('Community not found.')}</p>
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/communities">
        {t('← Back to communities')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{creating ? t('Create community') : t('Edit community')}</h1>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={submit}>
        <label className="block text-sm font-medium">
          {t('Organization')}
          <SearchableDropdown
            dropdownKey="organizations"
            value={selectedOrganization}
            onChange={(value) => setOrganizationId(typeof value === 'string' ? value : null)}
            selectedLabel={query.data?.organizationName}
            placeholder={t('Search organizations')}
          />
        </label>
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
          {save.isPending ? t('Saving…') : t('Save community')}
        </Button>
      </form>
    </section>
  )
}
