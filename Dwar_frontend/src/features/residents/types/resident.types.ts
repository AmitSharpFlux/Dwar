export interface Resident {
  id: string
  userId: string | null
  firstName: string
  lastName: string
  email: string | null
  phone: string | null
  residentTypeId: string
  scopeId: string
  organizationId: string
  communityId: string
  approvalStatus: string
  isActive: boolean
}
export interface ResidentRequest {
  organizationId: string
  communityId: string
  userId: string | null
  firstName: string
  lastName: string
  email: string | null
  phone: string | null
  residentTypeId: string
}
export interface Assignment {
  id: string
  residentId: string
  unitId: string
  relationshipTypeId: string
  isPrimaryContact: boolean
  startDate: string
  endDate: string | null
  isActive: boolean
}
