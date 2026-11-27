import type { PagedResult } from '../../../api/api.types'
import { identityApiClient as apiClient } from '../../../api/apiClient'
import { organizationEndpoints } from '../../../api/endpoints'
import type { Community, CommunityRequest } from '../types/community.types'
export const communityApi = {
  list: (page: number, pageSize: number, search: string, organizationId?: string, includeInactive = false) =>
    apiClient.get<never, PagedResult<Community>>(organizationEndpoints.communities, {
      params: { page, pageSize, search, organizationId, includeInactive },
    }),
  get: (id: string) => apiClient.get<never, Community>(organizationEndpoints.community(id)),
  create: (request: CommunityRequest) => apiClient.post<never, Community>(organizationEndpoints.communities, request),
  update: (id: string, request: CommunityRequest) => apiClient.put<never, Community>(organizationEndpoints.community(id), request),
  deactivate: (id: string) => apiClient.delete<never, object>(organizationEndpoints.community(id)),
  reactivate: (id: string) => apiClient.post<never, object>(`${organizationEndpoints.community(id)}/reactivate`),
}
