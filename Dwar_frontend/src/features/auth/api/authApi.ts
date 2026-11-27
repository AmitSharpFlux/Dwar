import { identityApiClient } from '../../../api/apiClient'
import { identityEndpoints } from '../../../api/endpoints'
import type { CurrentUser, LoginRequest, LoginResponse } from '../types/auth.types'

export const authApi = {
  login: (request: LoginRequest) => identityApiClient.post<never, LoginResponse>(identityEndpoints.login, request),
  getCurrentUser: () => identityApiClient.get<never, CurrentUser>(identityEndpoints.currentUser),
}
