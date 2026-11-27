import type { FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { lookupApi } from '../api/lookupApi'
import type { LookupValueRequest } from '../types/lookup.types'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { sortOrderRule } from '../../../validation/rules'
import { t } from '../../../i18n'

export default function LookupValueFormPage() {
  const { lookupTypeId = '', valueId } = useParams()
  const isCreating = !valueId
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const typeQuery = useQuery({
    queryKey: ['lookup-type', lookupTypeId],
    queryFn: () => lookupApi.getType(lookupTypeId),
    enabled: Boolean(lookupTypeId),
  })
  const valueQuery = useQuery({ queryKey: ['lookup-value', valueId], queryFn: () => lookupApi.getValue(valueId!), enabled: !isCreating })
  const save = useMutation({
    mutationFn: (request: LookupValueRequest) => (isCreating ? lookupApi.createValue(request) : lookupApi.updateValue(valueId!, request)),
    onSuccess: async () => {
      showSuccess(isCreating ? 'Lookup value created successfully.' : 'Lookup value updated successfully.')
      await queryClient.invalidateQueries({ queryKey: ['lookup-values', lookupTypeId] })
      navigate(`/lookup-types/${lookupTypeId}/values`)
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    save.mutate({
      lookupTypeId,
      code: String(form.get('code') ?? ''),
      label: String(form.get('label') ?? ''),
      sortOrder: Number(form.get('sortOrder') ?? 0),
    })
  }
  if (typeQuery.isLoading || (!isCreating && valueQuery.isLoading))
    return <p className="text-sm text-slate-600">{t('Loading lookup value…')}</p>
  if (typeQuery.isError || !typeQuery.data || (!isCreating && (valueQuery.isError || !valueQuery.data)))
    return (
      <p role="alert" className="text-sm text-rose-600">
        {typeQuery.error?.message ?? valueQuery.error?.message ?? t('Lookup value not found.')}
      </p>
    )
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to={`/lookup-types/${lookupTypeId}/values`}>
        {t('← Back to {{name}} values', { name: typeQuery.data.name })}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{isCreating ? t('Create lookup value') : t('Edit lookup value')}</h1>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={submit}>
        <label className="block text-sm font-medium">
          {t('Code')}
          <Input className="mt-2" name="code" required maxLength={100} defaultValue={valueQuery.data?.code ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {t('Label')}
          <Input className="mt-2" name="label" required maxLength={200} defaultValue={valueQuery.data?.label ?? ''} />
        </label>
        <label className="block text-sm font-medium">
          {t('Sort order')}
          <Input
            className="mt-2"
            name="sortOrder"
            type="number"
            min={sortOrderRule.min}
            max={sortOrderRule.max}
            required
            defaultValue={valueQuery.data?.sortOrder ?? 0}
          />
        </label>
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? t('Saving…') : t('Save lookup value')}
        </Button>
      </form>
    </section>
  )
}
