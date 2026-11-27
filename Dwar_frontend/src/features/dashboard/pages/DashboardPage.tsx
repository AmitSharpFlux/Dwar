import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { dashboardApi } from '../api/dashboardApi'
import { useTenantContextStore } from '../store/tenantContextStore'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'
export default function DashboardPage() {
  const organizationId = useTenantContextStore((s) => s.organizationId)
  const communityId = useTenantContextStore((s) => s.communityId)
  const query = useQuery({
    queryKey: ['dashboard-summary', organizationId, communityId],
    queryFn: () => dashboardApi.summary(organizationId!, communityId),
    enabled: !!organizationId,
  })
  if (!organizationId)
    return (
      <section>
        <h1 className="text-2xl font-bold">{t('Dashboard')}</h1>
        <div className={`${ui.panel} mt-6 p-8 text-center`}>
          <h2 className="font-semibold">{t('Select an organization')}</h2>
          <p className="mt-2 text-sm text-slate-500">{t('Choose an organization from the header to view its operational summary.')}</p>
        </div>
      </section>
    )
  if (query.isLoading) return <p className="text-sm text-slate-600">{t('Loading dashboard…')}</p>
  if (query.isError)
    return (
      <div role="alert" className={`${ui.panel} p-6 text-rose-600`}>
        {t('Unable to load the dashboard summary.')} {t(query.error.message)}
      </div>
    )
  const data = query.data!
  return (
    <section>
      <div>
        <h1 className="text-2xl font-bold">{data.organizationName}</h1>
        <p className="mt-1 text-sm text-slate-600">
          {data.communityName
            ? t('Community context: {{communityName}}', { communityName: data.communityName })
            : t('Organization-wide context')}
        </p>
      </div>
      <div className="mt-6 grid gap-4 sm:grid-cols-2">
        <Link to="/communities" className={`${ui.panel} p-6 transition hover:shadow-md`}>
          <p className="text-sm font-medium text-slate-500">{t('Active communities')}</p>
          <p className="mt-2 text-3xl font-bold">{data.activeCommunityCount}</p>
        </Link>
        <Link to="/memberships" className={`${ui.panel} p-6 transition hover:shadow-md`}>
          <p className="text-sm font-medium text-slate-500">{t('Active organization members')}</p>
          <p className="mt-2 text-3xl font-bold">{data.activeMembershipCount}</p>
        </Link>
      </div>
    </section>
  )
}
