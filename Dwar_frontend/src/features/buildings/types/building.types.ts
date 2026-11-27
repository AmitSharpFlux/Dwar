export interface Building {
  id: string
  organizationId: string
  communityId: string
  code: string
  name: string
  isActive: boolean
  createdAt: string
}
export interface BuildingRequest {
  organizationId: string
  communityId: string
  code: string
  name: string
}
