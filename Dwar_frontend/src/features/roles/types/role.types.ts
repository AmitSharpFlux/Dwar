export interface Role {
  id: string
  name: string
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}
export interface RolePermission {
  id: string
  code: string
  name: string
}
export interface RoleDetail extends Role {
  permissions: RolePermission[]
}
