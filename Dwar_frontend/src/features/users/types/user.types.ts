export interface UserRole {
  id: string
  name: string
}
export interface User {
  id: string
  email: string
  isActive: boolean
  roles: UserRole[]
  createdAt: string
  updatedAt: string | null
}
