import type { PagedResult } from '../../../api/api.types'
import { residentApiClient as apiClient } from '../../../api/apiClient'
import type { Unit, UnitRequest } from '../types/unit.types'
const root = '/api/resident/units'
export const unitApi = {
  list: (organizationId: string, communityId: string, page: number, search: string, includeInactive = false) =>
    apiClient.get<never, PagedResult<Unit>>(root, { params: { organizationId, communityId, page, pageSize: 20, search, includeInactive } }),
  get: (id: string, o: string, c: string) => apiClient.get<never, Unit>(`${root}/${id}`, { params: { organizationId: o, communityId: c } }),
  create: (r: UnitRequest) => apiClient.post<never, Unit>(root, r),
  update: (id: string, r: UnitRequest) => apiClient.put<never, Unit>(`${root}/${id}`, r),
  deactivate: (id: string, o: string, c: string) => apiClient.delete(`${root}/${id}`, { params: { organizationId: o, communityId: c } }),
  reactivate: (id: string, o: string, c: string) =>
    apiClient.post(`${root}/${id}/reactivate`, null, { params: { organizationId: o, communityId: c } }),
}
