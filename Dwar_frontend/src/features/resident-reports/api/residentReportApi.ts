import { residentApiClient as apiClient } from '../../../api/apiClient'
export interface CommunityReport {
  totalUnits: number
  occupiedUnits: number
  vacantUnits: number
  activeResidents: number
  pendingApprovals: number
  owners: number
  tenants: number
  residentsByBuilding: { buildingId: string | null; label: string; residentCount: number }[]
}
export const residentReportApi = {
  community: (organizationId: string, communityId: string) =>
    apiClient.get<never, CommunityReport>('/api/resident/reports/community-summary', { params: { organizationId, communityId } }),
}
