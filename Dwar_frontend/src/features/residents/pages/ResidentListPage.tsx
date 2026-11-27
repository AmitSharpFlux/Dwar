import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { residentApi } from '../api/residentApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { SearchInput } from '../../../design-system/components/Input'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { ui } from '../../../design-system/tokens'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { t } from '../../../i18n'
import { ApprovalBadge } from '../../../components/common/InactiveRecords/InactiveRecords'

export default function ResidentListPage() {
  const o = useTenantContextStore((s) => s.organizationId)
  const c = useTenantContextStore((s) => s.communityId)
  const has = useAuthStore((s) => s.hasPermission)
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const [page, setPage] = useState(1)
  const q = useQuery({
    queryKey: ['residents', o, c, page, debouncedSearch],
    queryFn: () => residentApi.list(o!, c!, page, debouncedSearch),
    enabled: !!o && !!c,
  })
  if (!o || !c) return <p className="text-sm text-slate-600">{t('Select an Organization and Community to manage Residents.')}</p>
  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Residents')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Resident registrations and approvals in the selected Community.')}</p>
        </div>
        <div className="flex w-full gap-3 sm:w-auto">
          <SearchInput
            aria-label={t('Search residents')}
            placeholder={t('Search residents')}
            value={search}
            onChange={(e) => {
              setSearch(e.target.value)
              setPage(1)
            }}
          />
          {has(permissions.residentsCreate) && (
            <Link className={ui.primaryButton} to="/residents/new">
              {t('Register resident')}
            </Link>
          )}
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {q.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading residents…')}</p>}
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
                    <th className="px-4 py-3">{t('Name')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                    <th className="px-4 py-3">{t('Contact')}</th>
                    <th className="px-4 py-3 text-right">{t('Actions')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {q.data.items.map((x) => (
                    <tr key={x.id}>
                      <td className="px-4 py-3 font-medium">
                        {x.firstName} {x.lastName}
                      </td>
                      <td className="px-4 py-3">
                        <ApprovalBadge status={x.approvalStatus} />
                      </td>
                      <td className="px-4 py-3">{x.email || t('Restricted')}</td>
                      <td className="px-4 py-3 text-right">
                        <Link className={ui.secondaryButton} to={`/residents/${x.id}`}>
                          {t('View')}
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {q.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No residents found.')}</p>}
            </div>
            <Pagination page={page} pageSize={20} totalCount={q.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
