import type { PagedResult } from '../../../api/api.types'
import { residentApiClient as apiClient } from '../../../api/apiClient'

export interface AuditEvent {
  id: string
  action: string
  actorUserId: string
  residentId: string | null
  unitId: string | null
  assignmentId: string | null
  beforeValues: string | null
  afterValues: string | null
  occurredAt: string
}

const root = '/api/resident/audit-events'
export const activityLogApi = {
  list: (organizationId: string, communityId: string, page: number, action: string) =>
    apiClient.get<never, PagedResult<AuditEvent>>(root, {
      params: { organizationId, communityId, page, pageSize: 20, action: action || undefined },
    }),
  actions: (organizationId: string, communityId: string) =>
    apiClient.get<never, string[]>(`${root}/actions`, { params: { organizationId, communityId } }),
}
