import type { PagedResult } from '../../../api/api.types'
import { identityApiClient } from '../../../api/apiClient'
import { identityEndpoints } from '../../../api/endpoints'
import type { Permission } from '../types/permission.types'

export const permissionApi = {
  list: (page: number, pageSize: number, search: string) =>
    identityApiClient.get<never, PagedResult<Permission>>(identityEndpoints.permissions, { params: { page, pageSize, search } }),
}
