import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { lookupApi } from '../api/lookupApi'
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

export default function LookupTypeListPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [showInactive, setShowInactive] = useState(false)
  const reactivate = useReactivate(lookupApi.reactivateType, 'lookup-types', 'Lookup type')
  const debouncedSearch = useDebouncedValue(search)
  const pageSize = 20
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const confirm = useConfirm()
  const hasPermission = useAuthStore((state) => state.hasPermission)
  const query = useQuery({
    queryKey: ['lookup-types', showInactive, page, pageSize, debouncedSearch],
    queryFn: () => lookupApi.listTypes(page, pageSize, debouncedSearch, showInactive),
  })
  const deactivate = useMutation({
    mutationFn: lookupApi.deactivateType,
    onSuccess: async () => {
      showSuccess(t('Lookup type deactivated successfully.'))
      await queryClient.invalidateQueries({ queryKey: ['lookup-types'] })
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  async function deactivateType(id: string, name: string) {
    const approved = await confirm({
      title: t('Deactivate lookup type?'),
      message: t('Are you sure you want to deactivate {{name}}? Its values will no longer be available through active dropdown sources.', {
        name,
      }),
      confirmLabel: t('Deactivate'),
      variant: 'danger',
    })
    if (approved) deactivate.mutate(id)
  }
  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Lookup management')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Manage reusable lookup types and their values.')}</p>
        </div>
        <div className="flex w-full gap-3 sm:w-auto">
          <SearchInput
            aria-label={t('Search lookup types')}
            placeholder={t('Search lookup types')}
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
          {hasPermission(permissions.lookupTypesCreate) && (
            <Link className={ui.primaryButton} to="/lookup-types/new">
              {t('New lookup type')}
            </Link>
          )}
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {query.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading lookup types…')}</p>}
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
                    <th className="px-4 py-3 text-right">{t('Actions')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {query.data.items.map((item) => (
                    <tr key={item.id}>
                      <td className="px-4 py-3 font-mono text-xs">{item.code}</td>
                      <td className="px-4 py-3 font-medium">{item.name}</td>
                      <td className="px-4 py-3 text-slate-500">{item.description || '—'}</td>
                      <td className="px-4 py-3">
                        <StatusBadge active={item.isActive} />
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex justify-end gap-2">
                          {!item.isActive && hasPermission(permissions.lookupTypesDeactivate) && (
                            <Button variant="secondary" disabled={reactivate.isPending} onClick={() => reactivate.mutate(item.id)}>
                              {t('Reactivate')}
                            </Button>
                          )}
                          {hasPermission(permissions.lookupValuesView) && (
                            <Link className={ui.secondaryButton} to={`/lookup-types/${item.id}/values`}>
                              {t('Values')}
                            </Link>
                          )}
                          {item.isActive && hasPermission(permissions.lookupTypesUpdate) && (
                            <Link className={ui.secondaryButton} to={`/lookup-types/${item.id}`}>
                              {t('Edit')}
                            </Link>
                          )}
                          {item.isActive && hasPermission(permissions.lookupTypesDeactivate) && (
                            <Button
                              variant="danger"
                              disabled={deactivate.isPending}
                              onClick={() => void deactivateType(item.id, item.name)}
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
              {query.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No lookup types found.')}</p>}
            </div>
            <Pagination page={page} pageSize={pageSize} totalCount={query.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
