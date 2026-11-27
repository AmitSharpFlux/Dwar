export interface Unit {
  id: string
  organizationId: string
  communityId: string
  buildingId: string | null
  unitNumber: string
  floorNumber: string | null
  unitTypeId: string
  occupancyStatusId: string
  isActive: boolean
}
export interface UnitRequest {
  organizationId: string
  communityId: string
  buildingId: string | null
  unitNumber: string
  floorNumber: string | null
  unitTypeId: string
  occupancyStatusId: string
}
