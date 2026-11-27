import type { FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { departmentApi } from '../api/departmentApi'
import type { DepartmentRequest } from '../types/department.types'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { sortOrderRule } from '../../../validation/rules'
import { t } from '../../../i18n'

export default function DepartmentFormPage() {
  const { id } = useParams()
  const isCreating = !id
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const query = useQuery({ queryKey: ['department', id], queryFn: () => departmentApi.get(id!), enabled: !isCreating })
  const save = useMutation({
    mutationFn: (request: DepartmentRequest) => (isCreating ? departmentApi.create(request) : departmentApi.update(id!, request)),
    onSuccess: async () => {
      showSuccess(isCreating ? 'Department created successfully.' : 'Department updated successfully.')
      await queryClient.invalidateQueries({ queryKey: ['departments'] })
      navigate('/departments')
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    save.mutate({
      code: String(form.get('code') ?? ''),
      name: String(form.get('name') ?? ''),
      sortOrder: Number(form.get('sortOrder') ?? 0),
    })
  }
  if (!isCreating && query.isLoading) return <p className="text-sm text-slate-600">{t('Loading department…')}</p>
  if (!isCreating && (query.isError || !query.data))
    return (
      <p role="alert" className="text-sm text-rose-600">
        {query.error?.message ?? t('Department not found.')}
      </p>
    )
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/departments">
        {t('← Back to departments')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{isCreating ? t('Create department') : t('Edit department')}</h1>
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
          {t('Sort order')}
          <Input
            className="mt-2"
            name="sortOrder"
            type="number"
            min={sortOrderRule.min}
            max={sortOrderRule.max}
            required
            defaultValue={query.data?.sortOrder ?? 0}
          />
        </label>
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? t('Saving…') : t('Save department')}
        </Button>
      </form>
    </section>
  )
}
