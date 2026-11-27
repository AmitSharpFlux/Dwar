import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { userApi } from '../api/userApi'
import { useDebouncedValue } from '../../../hooks/useDebouncedValue'
import { SearchInput } from '../../../design-system/components/Input'
import { Pagination } from '../../../components/common/Pagination/Pagination'
import { ui } from '../../../design-system/tokens'
import { useAuthStore } from '../../auth/store/authStore'
import { permissions } from '../../auth/permissions'
import { t } from '../../../i18n'

export default function UserListPage() {
  const canCreate = useAuthStore((state) => state.hasPermission(permissions.usersCreate))
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const pageSize = 20
  const query = useQuery({
    queryKey: ['users', page, pageSize, debouncedSearch],
    queryFn: () => userApi.list(page, pageSize, debouncedSearch),
  })

  return (
    <section>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold">{t('Users')}</h1>
          <p className="mt-1 text-sm text-slate-600">{t('Manage account status and role assignments.')}</p>
        </div>
        <div className="w-full sm:w-80">
          <SearchInput
            aria-label={t('Search users by email')}
            placeholder={t('Search by email')}
            value={search}
            onChange={(event) => {
              setSearch(event.target.value)
              setPage(1)
            }}
          />
          {canCreate && (
            <Link className={ui.primaryButton} to="/users/new">
              {t('New user')}
            </Link>
          )}
        </div>
      </div>
      <div className={`${ui.panel} mt-6 overflow-hidden`}>
        {query.isLoading && <p className="p-6 text-sm text-slate-500">{t('Loading users…')}</p>}
        {query.isError && (
          <p role="alert" className="p-6 text-sm text-rose-600">
            {t(query.error.message)}
          </p>
        )}
        {query.data && (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-4 py-3">{t('Email')}</th>
                    <th className="px-4 py-3">{t('Roles')}</th>
                    <th className="px-4 py-3">{t('Status')}</th>
                    <th className="px-4 py-3 text-right">{t('Action')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {query.data.items.map((user) => (
                    <tr key={user.id}>
                      <td className="px-4 py-3 font-medium">{user.email}</td>
                      <td className="px-4 py-3 text-slate-500">{user.roles.map((role) => role.name).join(', ') || t('No roles')}</td>
                      <td className="px-4 py-3">
                        <span
                          className={`rounded-full px-2 py-1 text-xs font-semibold ${user.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'}`}
                        >
                          {user.isActive ? t('Active') : t('Inactive')}
                        </span>
                      </td>
                      <td className="px-4 py-3 text-right">
                        <Link className="font-semibold text-indigo-600 hover:text-indigo-800" to={`/users/${user.id}`}>
                          {t('Manage')}
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {query.data.items.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No users found.')}</p>}
            </div>
            <Pagination page={page} pageSize={pageSize} totalCount={query.data.totalCount} onPageChange={setPage} />
          </>
        )}
      </div>
    </section>
  )
}
