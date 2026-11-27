import type { PagedResult } from '../../../api/api.types'
import { identityApiClient } from '../../../api/apiClient'
import { identityEndpoints } from '../../../api/endpoints'
import type { Role, RoleDetail } from '../types/role.types'

export const roleApi = {
  list: (page: number, pageSize: number, search: string) =>
    identityApiClient.get<never, PagedResult<Role>>(identityEndpoints.roles, { params: { page, pageSize, search } }),
  get: (id: string) => identityApiClient.get<never, RoleDetail>(identityEndpoints.role(id)),
  create: (name: string) => identityApiClient.post<never, Role>(identityEndpoints.roles, { name }),
  update: (id: string, name: string, isActive: boolean) =>
    identityApiClient.put<never, Role>(identityEndpoints.role(id), { name, isActive }),
  deactivate: (id: string) => identityApiClient.delete<never, object>(identityEndpoints.role(id)),
  assignPermission: (id: string, permissionId: string) =>
    identityApiClient.post<never, object>(identityEndpoints.rolePermissions(id), { permissionId }),
  removePermission: (id: string, permissionId: string) =>
    identityApiClient.delete<never, object>(identityEndpoints.rolePermission(id, permissionId)),
}
