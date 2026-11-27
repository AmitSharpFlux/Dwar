import type { PagedResult } from '../../../api/api.types'
import { masterDataApiClient } from '../../../api/apiClient'
import { masterDataEndpoints } from '../../../api/endpoints'
import type { LookupType, LookupTypeRequest, LookupValue, LookupValueRequest } from '../types/lookup.types'

export const lookupApi = {
  listTypes: (page: number, pageSize: number, search: string, includeInactive = false) =>
    masterDataApiClient.get<never, PagedResult<LookupType>>(masterDataEndpoints.lookupTypes, {
      params: { page, pageSize, search, includeInactive },
    }),
  getType: (id: string) => masterDataApiClient.get<never, LookupType>(masterDataEndpoints.lookupType(id)),
  createType: (request: LookupTypeRequest) => masterDataApiClient.post<never, LookupType>(masterDataEndpoints.lookupTypes, request),
  updateType: (id: string, request: LookupTypeRequest) =>
    masterDataApiClient.put<never, LookupType>(masterDataEndpoints.lookupType(id), request),
  deactivateType: (id: string) => masterDataApiClient.delete<never, object>(masterDataEndpoints.lookupType(id)),
  reactivateType: (id: string) => masterDataApiClient.post<never, object>(`${masterDataEndpoints.lookupType(id)}/reactivate`),
  listValues: (lookupTypeId: string, page: number, pageSize: number, search: string, includeInactive = false) =>
    masterDataApiClient.get<never, PagedResult<LookupValue>>(masterDataEndpoints.lookupValues, {
      params: { lookupTypeId, page, pageSize, search, includeInactive },
    }),
  getValue: (id: string) => masterDataApiClient.get<never, LookupValue>(masterDataEndpoints.lookupValue(id)),
  createValue: (request: LookupValueRequest) => masterDataApiClient.post<never, LookupValue>(masterDataEndpoints.lookupValues, request),
  updateValue: (id: string, request: LookupValueRequest) =>
    masterDataApiClient.put<never, LookupValue>(masterDataEndpoints.lookupValue(id), request),
  deactivateValue: (id: string) => masterDataApiClient.delete<never, object>(masterDataEndpoints.lookupValue(id)),
  reactivateValue: (id: string) => masterDataApiClient.post<never, object>(`${masterDataEndpoints.lookupValue(id)}/reactivate`),
}
