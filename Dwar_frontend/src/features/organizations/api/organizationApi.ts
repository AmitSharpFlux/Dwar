import type { PagedResult } from '../../../api/api.types'
import { identityApiClient as apiClient } from '../../../api/apiClient'
import { organizationEndpoints } from '../../../api/endpoints'
import type { Organization, OrganizationRequest } from '../types/organization.types'
export const organizationApi = {
  list: (page: number, pageSize: number, search: string, includeInactive = false) =>
    apiClient.get<never, PagedResult<Organization>>(organizationEndpoints.organizations, {
      params: { page, pageSize, search, includeInactive },
    }),
  get: (id: string) => apiClient.get<never, Organization>(organizationEndpoints.organization(id)),
  create: (request: OrganizationRequest) => apiClient.post<never, Organization>(organizationEndpoints.organizations, request),
  update: (id: string, request: OrganizationRequest) => apiClient.put<never, Organization>(organizationEndpoints.organization(id), request),
  deactivate: (id: string) => apiClient.delete<never, object>(organizationEndpoints.organization(id)),
  reactivate: (id: string) => apiClient.post<never, object>(`${organizationEndpoints.organization(id)}/reactivate`),
}
