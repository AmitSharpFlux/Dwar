import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { departmentApi } from '../api/departmentApi'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { SearchInput } from '../../../design-system/components/Input'
import { Button } from '../../../design-system/components/Button'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { useToast } from '../../../components/common/Toast/useToast'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { ShowInactiveToggle, StatusBadge } from '../../../components/common/InactiveRecords/InactiveRecords'
import { useReactivate } from '../../../components/common/InactiveRecords/useReactivate'
import { t } from '../../../i18n'

export default function DepartmentListPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [showInactive, setShowInactive] = useState(false)
  const reactivate = useReactivate(departmentApi.reactivate, 'departments', 'Department')
  const debouncedSearch = useDebouncedValue(search)
  const pageSize = 20
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const confirm = useConfirm()
  const hasPermission = useAuthStore((state) => state.hasPermission)
  const query = useQuery({
    queryKey: ['departments', showInactive, page, pageSize, debouncedSearch],
    queryFn: () => departmentApi.list(page, pageSize, debouncedSearch, showInactive),
  })
  const deactivate = useMutation({
    mutationFn: departmentApi.deactivate,
    onSuccess: async () => {
      showSuccess(t('Department deactivated successfully.'))
      await queryClient.invalidateQueries({ queryKey: ['departments'] })
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })

  async function deactivateDepartment(id: string, name: string) {
    const approved = await confirm({
      title: t('Deactivate department?'),
      message: t('Are you sure you want to deactivate {{name}}?', { name }),
      confirmLabel: t('Deactivate'),
      variant: 'danger',
    })
    if (approved) deactivate.mutate(id)
  }

  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Departments')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Manage department dropdown data.')}</p>
        </div>
        <div className="flex w-full gap-3 sm:w-auto">
          <SearchInput
            aria-label={t('Search departments')}
            placeholder={t('Search departments')}
            value={search}
            onChange={(event) => {
              setSearch(event.target.value)
              setPage(1)
            }}
          />
          <ShowInactiveToggle
            checked={showInactive}
            onChange={(checked) => {
              setShowInactive(checked)
              setPage(1)
            }}
          />
          {hasPermission(permissions.departmentsCreate) && (
            <Link className={ui.primaryButton} to="/departments/new">
              {t('New department')}
            </Link>
          )}
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {query.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading departments…')}</p>}
        {query.isError && (
          <p role="alert" className="p-6 text-sm text-rose-600">
            {t(query.error.message)}
          </p>
        )}
        {query.data && (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3">{t('Code')}</th>
                    <th className="px-4 py-3">{t('Name')}</th>
                    <th className="px-4 py-3">{t('Sort order')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                    <th className="px-4 py-3 text-right">{t('Actions')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {query.data.items.map((item) => (
                    <tr key={item.id}>
                      <td className="px-4 py-3 font-mono text-xs">{item.code}</td>
                      <td className="px-4 py-3 font-medium">{item.name}</td>
                      <td className="px-4 py-3">{item.sortOrder}</td>
                      <td className="px-4 py-3">
                        <StatusBadge active={item.isActive} />
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex justify-end gap-2">
                          {!item.isActive && hasPermission(permissions.departmentsDeactivate) && (
                            <Button variant="secondary" disabled={reactivate.isPending} onClick={() => reactivate.mutate(item.id)}>
                              {t('Reactivate')}
                            </Button>
                          )}
                          {item.isActive && hasPermission(permissions.departmentsUpdate) && (
                            <Link className={ui.secondaryButton} to={`/departments/${item.id}`}>
                              {t('Edit')}
                            </Link>
                          )}
                          {item.isActive && hasPermission(permissions.departmentsDeactivate) && (
                            <Button
                              variant="danger"
                              disabled={deactivate.isPending}
                              onClick={() => void deactivateDepartment(item.id, item.name)}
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
              {query.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No departments found.')}</p>}
            </div>
            <Pagination page={page} pageSize={pageSize} totalCount={query.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
