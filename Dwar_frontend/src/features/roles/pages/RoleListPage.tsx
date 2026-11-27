import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { roleApi } from '../api/roleApi'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { SearchInput } from '../../../design-system/components/Input'
import { Button } from '../../../design-system/components/Button'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { ui } from '../../../design-system/tokens'
import { useToast } from '../../../components/common/Toast/useToast'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { getApiErrorMessage } from '../../../api/apiClient'
import { t } from '../../../i18n'

export default function RoleListPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const pageSize = 20
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const confirm = useConfirm()
  const query = useQuery({
    queryKey: ['roles', page, pageSize, debouncedSearch],
    queryFn: () => roleApi.list(page, pageSize, debouncedSearch),
  })
  const deactivate = useMutation({
    mutationFn: roleApi.deactivate,
    onSuccess: async () => {
      showSuccess(t('Role deactivated successfully.'))
      await queryClient.invalidateQueries({ queryKey: ['roles'] })
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  async function deactivateRole(roleId: string, roleName: string) {
    const approved = await confirm({
      title: t('Deactivate role?'),
      message: t('Are you sure you want to deactivate the {{roleName}} role?', { roleName }),
      confirmLabel: t('Deactivate'),
      variant: 'danger',
    })
    if (approved) deactivate.mutate(roleId)
  }
  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Roles')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Create roles and manage permission assignments.')}</p>
        </div>
        <div className="flex w-full gap-3 sm:w-auto">
          <SearchInput
            aria-label={t('Search roles')}
            placeholder={t('Search roles')}
            value={search}
            onChange={(event) => {
              setSearch(event.target.value)
              setPage(1)
            }}
          />
          <Link className={ui.primaryButton} to="/roles/new">
            {t('New role')}
          </Link>
        </div>
      </div>
      {deactivate.error && (
        <p role="alert" className="mt-4 text-sm text-rose-600">
          {t(deactivate.error.message)}
        </p>
      )}
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {query.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading roles…')}</p>}
        {query.isError && <p className="p-6 text-sm text-rose-600">{t(query.error.message)}</p>}
        {query.data && (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3">{t('Name')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                    <th className="px-4 py-3 text-right">{t('Actions')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {query.data.items.map((role) => (
                    <tr key={role.id}>
                      <td className="px-4 py-3 font-medium">{role.name}</td>
                      <td className="px-4 py-3">{role.isActive ? t('Active') : t('Inactive')}</td>
                      <td className="px-4 py-3">
                        <div className="flex justify-end gap-2">
                          <Link className={ui.secondaryButton} to={`/roles/${role.id}`}>
                            {t('Manage')}
                          </Link>
                          {role.isActive && (
                            <Button
                              variant="danger"
                              disabled={deactivate.isPending}
                              onClick={() => void deactivateRole(role.id, role.name)}
                            >
                              {t('Deactivate')}
                            </Button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination page={page} pageSize={pageSize} totalCount={query.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
