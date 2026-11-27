export interface Community {
  id: string
  organizationId: string
  organizationName: string
  code: string
  name: string
  description: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}
export interface CommunityRequest {
  organizationId: string
  code: string
  name: string
  description: string | null
}
