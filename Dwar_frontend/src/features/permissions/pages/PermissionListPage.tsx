import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { permissionApi } from '../api/permissionApi'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { SearchInput } from '../../../design-system/components/Input'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

export default function PermissionListPage() {
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const pageSize = 20
  const query = useQuery({
    queryKey: ['permissions', page, pageSize, debouncedSearch],
    queryFn: () => permissionApi.list(page, pageSize, debouncedSearch),
  })
  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Permissions')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Review the permissions available for role assignment.')}</p>
        </div>
        <div className="w-full sm:w-80">
          <SearchInput
            aria-label={t('Search permissions')}
            placeholder={t('Search by code or name')}
            value={search}
            onChange={(event) => {
              setSearch(event.target.value)
              setPage(1)
            }}
          />
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {query.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading permissions…')}</p>}
        {query.isError && <p className="p-6 text-sm text-rose-600">{t(query.error.message)}</p>}
        {query.data && (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3">{t('Code')}</th>
                    <th className="px-4 py-3">{t('Name')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {query.data.items.map((permission) => (
                    <tr key={permission.id}>
                      <td className="px-4 py-3 font-mono text-xs">{permission.code}</td>
                      <td className="px-4 py-3 font-medium">{permission.name}</td>
                      <td className="px-4 py-3">{permission.isActive ? t('Active') : t('Inactive')}</td>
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
