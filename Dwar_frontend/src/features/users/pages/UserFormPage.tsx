import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { userApi } from '../api/userApi'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { Button } from '../../../design-system/components/Button'
import { ui } from '../../../design-system/tokens'
import { useToast } from '../../../components/common/Toast/useToast'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { getApiErrorMessage } from '../../../api/apiClient'
import { t } from '../../../i18n'

export default function UserFormPage() {
  const { id = '' } = useParams()
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const confirm = useConfirm()
  const [dropdownVersion, setDropdownVersion] = useState(0)
  const userQuery = useQuery({ queryKey: ['user', id], queryFn: () => userApi.get(id), enabled: Boolean(id) })
  const refresh = async () => {
    await queryClient.invalidateQueries({ queryKey: ['user', id] })
    await queryClient.invalidateQueries({ queryKey: ['users'] })
  }
  const statusMutation = useMutation({
    mutationFn: (isActive: boolean) => userApi.update(id, isActive),
    onSuccess: async (_, isActive) => {
      showSuccess(isActive ? t('User reactivated successfully.') : t('User deactivated successfully.'))
      await refresh()
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  const assignMutation = useMutation({
    mutationFn: (roleId: string) => userApi.assignRole(id, roleId),
    onSuccess: async () => {
      showSuccess(t('Role assigned successfully.'))
      setDropdownVersion((value) => value + 1)
      await refresh()
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  const removeMutation = useMutation({
    mutationFn: (roleId: string) => userApi.removeRole(id, roleId),
    onSuccess: async () => {
      showSuccess(t('Role removed successfully.'))
      await refresh()
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })

  if (userQuery.isLoading) return <p className="text-sm text-slate-600">{t('Loading user…')}</p>
  if (userQuery.isError || !userQuery.data)
    return (
      <p role="alert" className="text-sm text-rose-600">
        {userQuery.error?.message ?? t('User not found.')}
      </p>
    )
  const user = userQuery.data
  async function changeStatus() {
    const approved = await confirm({
      title: user.isActive ? 'Deactivate user?' : 'Reactivate user?',
      message: user.isActive
        ? t('Are you sure you want to deactivate {{email}}?', { email: user.email })
        : t('Are you sure you want to reactivate {{email}}?', { email: user.email }),
      confirmLabel: user.isActive ? 'Deactivate' : 'Reactivate',
      variant: user.isActive ? 'danger' : 'default',
    })
    if (approved) statusMutation.mutate(!user.isActive)
  }
  async function removeRole(roleId: string, roleName: string) {
    const approved = await confirm({
      title: t('Remove role?'),
      message: t('Are you sure you want to remove the {{roleName}} role from {{email}}?', { roleName, email: user.email }),
      confirmLabel: t('Remove role'),
      variant: 'danger',
    })
    if (approved) removeMutation.mutate(roleId)
  }

  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/users">
        {t('← Back to users')}
      </Link>
      <div className="mt-4 flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Manage user')}</h1>
          <p className="mt-1 text-sm text-slate-600">{user.email}</p>
        </div>
        <Button variant={user.isActive ? 'danger' : 'primary'} disabled={statusMutation.isPending} onClick={changeStatus}>
          {user.isActive ? t('Deactivate') : t('Reactivate')}
        </Button>
      </div>
      <div className={`${ui.panel} mt-6 p-6`}>
        <h2 className="font-semibold">{t('Assigned roles')}</h2>
        <div className="mt-4 space-y-2">
          {user.roles.map((role) => (
            <div key={role.id} className="flex items-center justify-between rounded-lg border border-slate-200 px-3 py-2">
              <span className="text-sm font-medium">{role.name}</span>
              <Button variant="secondary" disabled={removeMutation.isPending} onClick={() => void removeRole(role.id, role.name)}>
                {t('Remove')}
              </Button>
            </div>
          ))}
          {user.roles.length === 0 && <p className="text-sm text-slate-600">{t('No roles assigned.')}</p>}
        </div>
        <div className="mt-6">
          <label className="mb-2 block text-sm font-medium text-slate-700">{t('Assign another role')}</label>
          <SearchableDropdown
            key={dropdownVersion}
            dropdownKey="roles"
            value={null}
            excludeValues={user.roles.map((role) => role.id)}
            disabled={assignMutation.isPending}
            placeholder={t('Search active roles')}
            onChange={(value) => {
              if (typeof value === 'string') assignMutation.mutate(value)
            }}
          />
        </div>
      </div>
    </section>
  )
}
