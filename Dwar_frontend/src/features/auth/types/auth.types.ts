export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  token: string
  expiresAt: string
}

export interface CurrentUser {
  id: string
  email: string
  roles: string[]
  permissions: string[]
}
