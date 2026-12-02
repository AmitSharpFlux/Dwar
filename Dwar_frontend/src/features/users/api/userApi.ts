import type { PagedResult } from '../../../api/api.types'
import { identityApiClient } from '../../../api/apiClient'
import { identityEndpoints } from '../../../api/endpoints'
import type { User } from '../types/user.types'

export const userApi = {
  list: (page: number, pageSize: number, search: string) =>
    identityApiClient.get<never, PagedResult<User>>(identityEndpoints.users, { params: { page, pageSize, search } }),
  create: (request: { email: string; password: string; roleIds: string[]; language?: string }) =>
    identityApiClient.post<never, User>(identityEndpoints.users, request),
  get: (id: string) => identityApiClient.get<never, User>(identityEndpoints.user(id)),
  update: (id: string, isActive: boolean) => identityApiClient.put<never, User>(identityEndpoints.user(id), { isActive }),
  assignRole: (id: string, roleId: string) => identityApiClient.post<never, object>(identityEndpoints.userRoles(id), { roleId }),
  removeRole: (id: string, roleId: string) => identityApiClient.delete<never, object>(identityEndpoints.userRole(id, roleId)),
}
