import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { lookupApi } from '../api/lookupApi'
import { Button } from '../../../design-system/components/Button'
import { SearchInput } from '../../../design-system/components/Input'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { useToast } from '../../../components/common/Toast/useToast'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { ShowInactiveToggle, StatusBadge } from '../../../components/common/InactiveRecords/InactiveRecords'
import { useReactivate } from '../../../components/common/InactiveRecords/useReactivate'
import { t } from '../../../i18n'

export default function LookupValueListPage() {
  const { lookupTypeId = '' } = useParams()
  const navigate = useNavigate()
  const [page, setPage] = useState(1)
  const [typePage, setTypePage] = useState(1)
  const [search, setSearch] = useState('')
  const [showInactive, setShowInactive] = useState(false)
  const reactivate = useReactivate(lookupApi.reactivateValue, 'lookup-values', 'Lookup value')
  const debouncedSearch = useDebouncedValue(search)
  const pageSize = 20
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const confirm = useConfirm()
  const hasPermission = useAuthStore((state) => state.hasPermission)
  const typeQuery = useQuery({
    queryKey: ['lookup-type', lookupTypeId],
    queryFn: () => lookupApi.getType(lookupTypeId),
    enabled: Boolean(lookupTypeId),
  })
  const typeOptions = useQuery({
    queryKey: ['lookup-type-options', typePage],
    queryFn: () => lookupApi.listTypes(typePage, 20, ''),
  })
  const values = useQuery({
    queryKey: ['lookup-values', lookupTypeId, showInactive, page, pageSize, debouncedSearch],
    queryFn: () => lookupApi.listValues(lookupTypeId, page, pageSize, debouncedSearch, showInactive),
    enabled: Boolean(lookupTypeId),
  })
  const deactivate = useMutation({
    mutationFn: lookupApi.deactivateValue,
    onSuccess: async () => {
      showSuccess(t('Lookup value deactivated successfully.'))
      await queryClient.invalidateQueries({
        queryKey: ['lookup-values', lookupTypeId],
      })
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })

  async function deactivateValue(id: string, label: string) {
    const approved = await confirm({
      title: t('Deactivate lookup value?'),
      message: t('Are you sure you want to deactivate {{label}}?', { label }),
      confirmLabel: t('Deactivate'),
      variant: 'danger',
    })
    if (approved) deactivate.mutate(id)
  }

  const typeTotal = typeOptions.data?.totalCount ?? 0
  const hasPrevious = typePage > 1
  const hasNext = typePage * 20 < typeTotal

  return (
    <section>
      <Link className="text-sm font-semibold text-indigo-600" to="/lookup-types">
        {t('← Back to lookup types')}
      </Link>
      <div className="mt-4 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{typeQuery.data?.name ?? t('Lookup values')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Manage values for this lookup type.')}</p>
        </div>
        <div className="flex w-full gap-3 sm:w-auto">
          <SearchInput
            aria-label={t('Search lookup values')}
            placeholder={t('Search by code or label')}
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
          {hasPermission(permissions.lookupValuesCreate) && (
            <Link className={ui.primaryButton} to={`/lookup-types/${lookupTypeId}/values/new`}>
              {t('New value')}
            </Link>
          )}
        </div>
      </div>
      <div className={`${ui.panel} mt-6 p-4`}>
        <label className="block text-sm font-medium text-slate-700">
          {t('Selected lookup type')}
          <select
            className="mt-2 w-full sm:max-w-md"
            value={lookupTypeId}
            onChange={(event) => {
              setPage(1)
              navigate(`/lookup-types/${event.target.value}/values`)
            }}
          >
            {typeQuery.data && !typeOptions.data?.items.some((item) => item.id === typeQuery.data?.id) && (
              <option value={typeQuery.data.id}>{typeQuery.data.name}</option>
            )}
            {typeOptions.data?.items.map((item) => (
              <option key={item.id} value={item.id}>
                {item.name} ({item.code})
              </option>
            ))}
          </select>
        </label>
        <div className="mt-3 flex items-center gap-2">
          <Button variant="secondary" disabled={!hasPrevious || typeOptions.isFetching} onClick={() => setTypePage((value) => value - 1)}>
            {t('Previous types')}
          </Button>
          <span className="text-xs text-slate-500">
            {t('Type page')} {typePage}
          </span>
          <Button variant="secondary" disabled={!hasNext || typeOptions.isFetching} onClick={() => setTypePage((value) => value + 1)}>
            {t('Next types')}
          </Button>
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {values.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading lookup values…')}</p>}
        {values.isError && (
          <p role="alert" className="p-6 text-sm text-rose-600">
            {t(values.error.message)}
          </p>
        )}
        {values.data && (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3">{t('Code')}</th>
                    <th className="px-4 py-3">{t('Label')}</th>
                    <th className="px-4 py-3">{t('Sort order')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                    <th className="px-4 py-3 text-right">{t('Actions')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {values.data.items.map((item) => (
                    <tr key={item.id}>
                      <td className="px-4 py-3 font-mono text-xs">{item.code}</td>
                      <td className="px-4 py-3 font-medium">{item.label}</td>
                      <td className="px-4 py-3">{item.sortOrder}</td>
                      <td className="px-4 py-3">
                        <StatusBadge active={item.isActive} />
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex justify-end gap-2">
                          {!item.isActive && hasPermission(permissions.lookupValuesDeactivate) && (
                            <Button variant="secondary" disabled={reactivate.isPending} onClick={() => reactivate.mutate(item.id)}>
                              {t('Reactivate')}
                            </Button>
                          )}
                          {item.isActive && hasPermission(permissions.lookupValuesUpdate) && (
                            <Link className={ui.secondaryButton} to={`/lookup-types/${lookupTypeId}/values/${item.id}`}>
                              {t('Edit')}
                            </Link>
                          )}
                          {item.isActive && hasPermission(permissions.lookupValuesDeactivate) && (
                            <Button
                              variant="danger"
                              disabled={deactivate.isPending}
                              onClick={() => void deactivateValue(item.id, item.label)}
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
              {values.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No values found.')}</p>}
            </div>
            <Pagination page={page} pageSize={pageSize} totalCount={values.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
