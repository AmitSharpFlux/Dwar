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
  /** Chargeable area for maintenance billing. */
  areaSqFt: number | null
}
export interface UnitRequest {
  organizationId: string
  communityId: string
  buildingId: string | null
  unitNumber: string
  floorNumber: string | null
  unitTypeId: string
  occupancyStatusId: string
  areaSqFt: number | null
}
