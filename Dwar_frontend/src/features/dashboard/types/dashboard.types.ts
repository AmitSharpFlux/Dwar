export interface DashboardSummary {
  organizationId: string
  organizationName: string
  communityId: string | null
  communityName: string | null
  activeCommunityCount: number
  activeMembershipCount: number
}
