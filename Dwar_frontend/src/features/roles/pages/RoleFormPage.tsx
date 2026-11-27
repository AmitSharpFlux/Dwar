import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { roleApi } from '../api/roleApi'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { useToast } from '../../../components/common/Toast/useToast'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { getApiErrorMessage } from '../../../api/apiClient'
import { t } from '../../../i18n'

export default function RoleFormPage() {
  const { id } = useParams()
  const isCreating = !id
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const confirm = useConfirm()
  const [dropdownVersion, setDropdownVersion] = useState(0)
  const roleQuery = useQuery({ queryKey: ['role', id], queryFn: () => roleApi.get(id!), enabled: !isCreating })

  const save = useMutation({
    mutationFn: ({ name, isActive }: { name: string; isActive: boolean }) =>
      isCreating ? roleApi.create(name) : roleApi.update(id!, name, isActive),
    onSuccess: async (role) => {
      showSuccess(isCreating ? 'Role created successfully.' : 'Role updated successfully.')
      await queryClient.invalidateQueries({ queryKey: ['roles'] })
      if (isCreating) navigate(`/roles/${role.id}`, { replace: true })
      else await queryClient.invalidateQueries({ queryKey: ['role', id] })
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  const refreshRole = () => queryClient.invalidateQueries({ queryKey: ['role', id] })
  const assign = useMutation({
    mutationFn: (permissionId: string) => roleApi.assignPermission(id!, permissionId),
    onSuccess: async () => {
      showSuccess(t('Permission assigned successfully.'))
      setDropdownVersion((value) => value + 1)
      await refreshRole()
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  const remove = useMutation({
    mutationFn: (permissionId: string) => roleApi.removePermission(id!, permissionId),
    onSuccess: async () => {
      showSuccess(t('Permission removed successfully.'))
      await refreshRole()
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    save.mutate({ name: String(form.get('name') ?? ''), isActive: isCreating || form.get('isActive') === 'on' })
  }
  async function removePermission(permissionId: string, permissionName: string) {
    const approved = await confirm({
      title: t('Remove permission?'),
      message: t('Are you sure you want to remove the {{permissionName}} permission from this role?', { permissionName }),
      confirmLabel: t('Remove permission'),
      variant: 'danger',
    })
    if (approved) remove.mutate(permissionId)
  }

  if (!isCreating && roleQuery.isLoading) return <p className="text-sm text-slate-600">{t('Loading role…')}</p>
  if (!isCreating && (roleQuery.isError || !roleQuery.data))
    return (
      <p role="alert" className="text-sm text-rose-600">
        {roleQuery.error?.message ?? t('Role not found.')}
      </p>
    )

  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/roles">
        {t('← Back to roles')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{isCreating ? t('Create role') : t('Manage role')}</h1>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={handleSubmit}>
        <label className="block text-sm font-medium">
          {t('Role name')}
          <Input className="mt-2" name="name" required maxLength={100} defaultValue={roleQuery.data?.name ?? ''} />
        </label>
        {!isCreating && (
          <label className="flex items-center gap-3 text-sm font-medium">
            <input name="isActive" type="checkbox" defaultChecked={roleQuery.data?.isActive} />
            {t('Active')}
          </label>
        )}
        <Button type="submit" disabled={save.isPending}>
          {save.isPending ? t('Saving…') : t('Save role')}
        </Button>
      </form>
      {!isCreating && roleQuery.data && (
        <div className={`${ui.panel} mt-6 p-6`}>
          <h2 className="font-semibold">{t('Assigned permissions')}</h2>
          <div className="mt-4 space-y-2">
            {roleQuery.data.permissions.map((permission) => (
              <div key={permission.id} className="flex items-center justify-between rounded-lg border border-slate-200 px-3 py-2">
                <div>
                  <p className="text-sm font-medium">{permission.name}</p>
                  <p className="text-xs text-slate-500">{permission.code}</p>
                </div>
                <Button
                  variant="secondary"
                  disabled={remove.isPending}
                  onClick={() => void removePermission(permission.id, permission.name)}
                >
                  {t('Remove')}
                </Button>
              </div>
            ))}
            {roleQuery.data.permissions.length === 0 && <p className="text-sm text-slate-600">{t('No permissions assigned.')}</p>}
          </div>
          <div className="mt-6">
            <label className="mb-2 block text-sm font-medium">{t('Assign permission')}</label>
            <SearchableDropdown
              key={dropdownVersion}
              dropdownKey="permissions"
              value={null}
              excludeValues={roleQuery.data.permissions.map((permission) => permission.id)}
              disabled={assign.isPending}
              placeholder={t('Search active permissions')}
              onChange={(value) => {
                if (typeof value === 'string') assign.mutate(value)
              }}
            />
          </div>
        </div>
      )}
    </section>
  )
}
