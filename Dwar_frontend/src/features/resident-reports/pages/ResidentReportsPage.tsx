import { useQuery } from '@tanstack/react-query'
import { residentReportApi } from '../api/residentReportApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'
export default function ResidentReportsPage() {
  const o = useTenantContextStore((s) => s.organizationId),
    c = useTenantContextStore((s) => s.communityId),
    q = useQuery({ queryKey: ['resident-report', o, c], queryFn: () => residentReportApi.community(o!, c!), enabled: !!o && !!c })
  if (!o || !c) return <p>{t('Select an Organization and Community.')}</p>
  if (q.isLoading) return <p>{t('Loading report…')}</p>
  if (q.isError) return <p role="alert">{t(q.error.message)}</p>
  const d = q.data!
  return (
    <section>
      <h1 className="text-2xl font-bold">{t('Resident reports')}</h1>
      <div className="mt-5 grid gap-4 sm:grid-cols-3">
        {Object.entries({
          Units: d.totalUnits,
          Occupied: d.occupiedUnits,
          Vacant: d.vacantUnits,
          'Active residents': d.activeResidents,
          'Pending approvals': d.pendingApprovals,
          Owners: d.owners,
          Tenants: d.tenants,
        }).map(([k, v]) => (
          <div className={`${ui.panel} p-5`} key={k}>
            <p className="text-sm text-slate-600">{t(k)}</p>
            <p className="text-2xl font-bold">{v}</p>
          </div>
        ))}
      </div>
    </section>
  )
}
