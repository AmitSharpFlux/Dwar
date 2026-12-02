import { identityApiClient } from '../../../api/apiClient'
import { identityEndpoints } from '../../../api/endpoints'
import type { CurrentUser, LoginRequest, LoginResponse } from '../types/auth.types'

export const authApi = {
  login: (request: LoginRequest) => identityApiClient.post<never, LoginResponse>(identityEndpoints.login, request),
  forgotPassword: (email: string, language: string) =>
    identityApiClient.post<never, object>(identityEndpoints.forgotPassword, { email, language }),
  resetPassword: (token: string, newPassword: string, language: string) =>
    identityApiClient.post<never, object>(identityEndpoints.resetPassword, { token, newPassword, language }),
  getCurrentUser: () => identityApiClient.get<never, CurrentUser>(identityEndpoints.currentUser),
}
