export interface Organization {
  id: string
  code: string
  name: string
  description: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}
export interface OrganizationRequest {
  code: string
  name: string
  description: string | null
}
