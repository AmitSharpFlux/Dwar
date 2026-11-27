import type { PagedResult } from '../../../api/api.types'
import { residentApiClient as apiClient } from '../../../api/apiClient'
import type { Resident, ResidentRequest, Assignment } from '../types/resident.types'
const root = '/api/resident/residents'
const scope = (o: string, c: string) => ({ organizationId: o, communityId: c })
export const residentApi = {
  list: (o: string, c: string, page: number, search: string) =>
    apiClient.get<never, PagedResult<Resident>>(root, { params: { ...scope(o, c), page, pageSize: 20, search } }),
  get: (id: string, o: string, c: string) => apiClient.get<never, Resident>(`${root}/${id}`, { params: scope(o, c) }),
  create: (r: ResidentRequest) => apiClient.post<never, Resident>(root, r),
  update: (id: string, o: string, c: string, r: Omit<ResidentRequest, 'organizationId' | 'communityId' | 'userId'>) =>
    apiClient.put<never, Resident>(`${root}/${id}`, r, { params: scope(o, c) }),
  transition: (id: string, o: string, c: string, action: string, reason?: string) =>
    action === 'deactivate'
      ? apiClient.delete(`${root}/${id}`, { params: scope(o, c) })
      : apiClient.post(`${root}/${id}/${action}`, reason ? { reason } : {}, { params: scope(o, c) }),
  assignments: (id: string, o: string, c: string) => apiClient.get<never, Assignment[]>(`${root}/${id}/units`, { params: scope(o, c) }),
  assign: (
    id: string,
    o: string,
    c: string,
    r: { unitId: string; relationshipTypeId: string; isPrimaryContact: boolean; startDate: string; endDate: null },
  ) => apiClient.post<never, Assignment>(`${root}/${id}/units`, r, { params: scope(o, c) }),
  removeAssignment: (id: string, a: string, o: string, c: string) => apiClient.delete(`${root}/${id}/units/${a}`, { params: scope(o, c) }),
}
