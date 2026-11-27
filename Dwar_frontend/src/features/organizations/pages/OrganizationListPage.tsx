import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { organizationApi } from '../api/organizationApi'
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
export default function OrganizationListPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [showInactive, setShowInactive] = useState(false)
  const reactivate = useReactivate(organizationApi.reactivate, 'organizations', 'Organization')
  const debounced = useDebouncedValue(search)
  const pageSize = 20
  const client = useQueryClient()
  const { showSuccess, showError } = useToast()
  const confirm = useConfirm()
  const hasPermission = useAuthStore((s) => s.hasPermission)
  const query = useQuery({
    queryKey: ['organizations', showInactive, page, pageSize, debounced],
    queryFn: () => organizationApi.list(page, pageSize, debounced, showInactive),
  })
  const deactivate = useMutation({
    mutationFn: organizationApi.deactivate,
    onSuccess: async () => {
      showSuccess(t('Organization deactivated successfully.'))
      await client.invalidateQueries({ queryKey: ['organizations'] })
    },
    onError: (e) => showError(getApiErrorMessage(e)),
  })
  async function remove(id: string, name: string) {
    if (
      await confirm({
        title: t('Deactivate organization?'),
        message: t('Are you sure you want to deactivate {{name}}?', { name }),
        confirmLabel: t('Deactivate'),
        variant: 'danger',
      })
    )
      deactivate.mutate(id)
  }
  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Organizations')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Manage tenant ownership boundaries.')}</p>
        </div>
        <div className="flex w-full gap-3 sm:w-auto">
          <SearchInput
            aria-label={t('Search organizations')}
            placeholder={t('Search organizations')}
            value={search}
            onChange={(e) => {
              setSearch(e.target.value)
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
          {hasPermission(permissions.organizationsCreate) && (
            <Link className={ui.primaryButton} to="/organizations/new">
              {t('New organization')}
            </Link>
          )}
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {query.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading organizations…')}</p>}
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
                    <th className="px-4 py-3">{t('Description')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                    <th className="px-4 py-3">{t('Actions')}</th>
                  </tr>
                </thead>
                <tbody>
                  {query.data.items.map((item) => (
                    <tr key={item.id} className="border-t">
                      <td className="px-4 py-3 font-mono text-xs">{item.code}</td>
                      <td className="px-4 py-3 font-medium">{item.name}</td>
                      <td className="px-4 py-3 text-slate-500">{item.description || '—'}</td>
                      <td className="px-4 py-3">
                        <StatusBadge active={item.isActive} />
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex justify-end gap-2">
                          {!item.isActive && hasPermission(permissions.organizationsDeactivate) && (
                            <Button variant="secondary" disabled={reactivate.isPending} onClick={() => reactivate.mutate(item.id)}>
                              {t('Reactivate')}
                            </Button>
                          )}
                          {item.isActive && hasPermission(permissions.organizationsUpdate) && (
                            <Link className={ui.secondaryButton} to={`/organizations/${item.id}`}>
                              {t('Edit')}
                            </Link>
                          )}
                          {item.isActive && hasPermission(permissions.organizationsDeactivate) && (
                            <Button variant="danger" disabled={deactivate.isPending} onClick={() => void remove(item.id, item.name)}>
                              {t('Deactivate')}
                            </Button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {query.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No organizations found.')}</p>}
            </div>
            <Pagination page={page} pageSize={pageSize} totalCount={query.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
