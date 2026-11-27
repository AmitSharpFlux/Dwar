import type { PagedResult } from '../../../api/api.types'
import { residentApiClient as apiClient } from '../../../api/apiClient'
import type { Building, BuildingRequest } from '../types/building.types'
const root = '/api/resident/buildings'
export const buildingApi = {
  list: (organizationId: string, communityId: string, page: number, search: string, includeInactive = false) =>
    apiClient.get<never, PagedResult<Building>>(root, {
      params: { organizationId, communityId, page, pageSize: 20, search, includeInactive },
    }),
  get: (id: string, o: string, c: string) =>
    apiClient.get<never, Building>(`${root}/${id}`, { params: { organizationId: o, communityId: c } }),
  create: (r: BuildingRequest) => apiClient.post<never, Building>(root, r),
  update: (id: string, r: BuildingRequest) => apiClient.put<never, Building>(`${root}/${id}`, r),
  deactivate: (id: string, o: string, c: string) => apiClient.delete(`${root}/${id}`, { params: { organizationId: o, communityId: c } }),
  reactivate: (id: string, o: string, c: string) =>
    apiClient.post(`${root}/${id}/reactivate`, null, { params: { organizationId: o, communityId: c } }),
}
