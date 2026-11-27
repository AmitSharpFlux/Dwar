import { organizationApiClient as api } from '../../../api/apiClient'
import type { DashboardSummary } from '../types/dashboard.types'
export const dashboardApi = {
  summary: (organizationId: string, communityId: string | null) =>
    api.get<never, DashboardSummary>('/api/organization/dashboard/summary', {
      params: { organizationId, communityId: communityId || undefined },
    }),
}
