import type { PagedResult } from '../../../api/api.types'
import { masterDataApiClient } from '../../../api/apiClient'
import { masterDataEndpoints } from '../../../api/endpoints'
import type { Department, DepartmentRequest } from '../types/department.types'

export const departmentApi = {
  list: (page: number, pageSize: number, search: string, includeInactive = false) =>
    masterDataApiClient.get<never, PagedResult<Department>>(masterDataEndpoints.departments, {
      params: { page, pageSize, search, includeInactive },
    }),
  get: (id: string) => masterDataApiClient.get<never, Department>(masterDataEndpoints.department(id)),
  create: (request: DepartmentRequest) => masterDataApiClient.post<never, Department>(masterDataEndpoints.departments, request),
  update: (id: string, request: DepartmentRequest) =>
    masterDataApiClient.put<never, Department>(masterDataEndpoints.department(id), request),
  deactivate: (id: string) => masterDataApiClient.delete<never, object>(masterDataEndpoints.department(id)),
  reactivate: (id: string) => masterDataApiClient.post<never, object>(`${masterDataEndpoints.department(id)}/reactivate`),
}
