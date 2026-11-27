import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { unitApi } from '../api/unitApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { SearchInput } from '../../../design-system/components/Input'
import { Button } from '../../../design-system/components/Button'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { ui } from '../../../design-system/tokens'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import { useToast } from '../../../components/common/Toast/useToast'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ShowInactiveToggle, StatusBadge } from '../../../components/common/InactiveRecords/InactiveRecords'
import { useReactivate } from '../../../components/common/InactiveRecords/useReactivate'
import { t } from '../../../i18n'

export default function UnitListPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const has = useAuthStore((s) => s.hasPermission)
  const [search, setSearch] = useState('')
  const [showInactive, setShowInactive] = useState(false)
  const reactivate = useReactivate((id: string) => unitApi.reactivate(id, o!, c!), 'units', 'Unit')
  const debouncedSearch = useDebouncedValue(search)
  const [page, setPage] = useState(1)
  const confirm = useConfirm()
  const toast = useToast()
  const qc = useQueryClient()
  const q = useQuery({
    queryKey: ['units', o, c, showInactive, page, debouncedSearch],
    queryFn: () => unitApi.list(o!, c!, page, debouncedSearch, showInactive),
    enabled: !!o && !!c,
  })
  const remove = useMutation({
    mutationFn: (id: string) => unitApi.deactivate(id, o!, c!),
    onSuccess: async () => {
      toast.showSuccess(t('Unit deactivated successfully.'))
      await qc.invalidateQueries({ queryKey: ['units'] })
    },
    onError: (e) => toast.showError(getApiErrorMessage(e)),
  })
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to manage Units.')}</p>
  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Units')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Residential units in the selected Community.')}</p>
        </div>
        <div className="flex w-full gap-3 sm:w-auto">
          <SearchInput
            aria-label={t('Search unit number')}
            placeholder={t('Search unit number')}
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
          {has(permissions.unitsCreate) && (
            <Link className={ui.primaryButton} to="/units/new">
              {t('New unit')}
            </Link>
          )}
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {q.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading units…')}</p>}
        {q.isError && (
          <p role="alert" className="p-6 text-sm text-rose-600">
            {t(q.error.message)}
          </p>
        )}
        {q.data && (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3">{t('Unit')}</th>
                    <th className="px-4 py-3">{t('Floor')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                    <th className="px-4 py-3 text-right">{t('Actions')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {q.data.items.map((x) => (
                    <tr key={x.id}>
                      <td className="px-4 py-3 font-medium">{x.unitNumber}</td>
                      <td className="px-4 py-3">{x.floorNumber || '—'}</td>
                      <td className="px-4 py-3">
                        <StatusBadge active={x.isActive} />
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex justify-end gap-2">
                          {!x.isActive && has(permissions.unitsDeactivate) && (
                            <Button variant="secondary" disabled={reactivate.isPending} onClick={() => reactivate.mutate(x.id)}>
                              {t('Reactivate')}
                            </Button>
                          )}
                          {x.isActive && has(permissions.unitsUpdate) && (
                            <Link className={ui.secondaryButton} to={`/units/${x.id}`}>
                              {t('Edit')}
                            </Link>
                          )}
                          {x.isActive && has(permissions.unitsDeactivate) && (
                            <Button
                              variant="danger"
                              disabled={remove.isPending}
                              onClick={async () => {
                                if (
                                  await confirm({
                                    title: t('Deactivate unit?'),
                                    message: t('Are you sure you want to deactivate unit {{unitNumber}}?', { unitNumber: x.unitNumber }),
                                    confirmLabel: t('Deactivate'),
                                    variant: 'danger',
                                  })
                                )
                                  remove.mutate(x.id)
                              }}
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
              {q.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No units found.')}</p>}
            </div>
            <Pagination page={page} pageSize={20} totalCount={q.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
