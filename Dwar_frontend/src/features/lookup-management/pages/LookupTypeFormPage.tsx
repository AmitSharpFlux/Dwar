import type { FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { lookupApi } from '../api/lookupApi'
import type { LookupTypeRequest } from '../types/lookup.types'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

export default function LookupTypeFormPage() {
  const { id } = useParams()
  const isCreating = !id
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const query = useQuery({ queryKey: ['lookup-type', id], queryFn: () => lookupApi.getType(id!), enabled: !isCreating })
  const save = useMutation({
    mutationFn: (request: LookupTypeRequest) => (isCreating ? lookupApi.createType(request) : lookupApi.updateType(id!, request)),
    onSuccess: async (item) => {
      showSuccess(isCreating ? 'Lookup type created successfully.' : 'Lookup type updated successfully.')
      await queryClient.invalidateQueries({ queryKey: ['lookup-types'] })
      navigate(`/lookup-types/${item.id}/values`)
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const description = String(form.get('description') ?? '').trim()
    save.mutate({ code: String(form.get('code') ?? ''), name: String(form.get('name') ?? ''), description: description || null })
  }
  if (!isCreating && query.isLoading) return <p className="text-sm text-slate-600">{t('Loading lookup type…')}</p>
  if (!isCreating && (query.isError || !query.data))
    return (
      <p role="alert" className="text-sm text-rose-600">
        {query.error?.message ?? t('Lookup type not found.')}
      </p>
    )
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/lookup-types">
        {t('← Back to lookup types')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{isCreating ? t('Create lookup type') : t('Edit lookup type')}</h1>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={submit}>
        <label className="block text-sm font-medium">
          {t('Code')}
          <Input className="mt-2" name="code" required maxLength={100} defaultValue={query.data?.code ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {t('Name')}
          <Input className="mt-2" name="name" required maxLength={200} defaultValue={query.data?.name ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {t('Description')}
          <textarea
            className="mt-2 min-h-28 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-100"
            name="description"
            defaultValue={query.data?.description ?? ''}
          />
        </label>
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? t('Saving…') : t('Save lookup type')}
        </Button>
      </form>
    </section>
  )
}
