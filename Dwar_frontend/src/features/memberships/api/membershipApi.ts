import { organizationApiClient as api } from '../../../api/apiClient'
import type {
  Invitation,
  Membership,
  MembershipStatus,
  DirectMembershipRequest,
  InvitationRequest,
  InvitationResult,
} from '../types/membership.types'
const root = '/api/organization/memberships'
export const membershipApi = {
  statuses: () => api.get<never, MembershipStatus[]>(`${root}/statuses`),
  list: (organizationId: string) => api.get<never, Membership[]>(`${root}/organizations/${organizationId}`),
  direct: (organizationId: string, request: DirectMembershipRequest) =>
    api.post<never, Membership>(`${root}/organizations/${organizationId}/direct`, request),
  directCommunity: (organizationId: string, communityId: string, request: DirectMembershipRequest) =>
    api.post<never, Membership>(`${root}/organizations/${organizationId}/communities/${communityId}/direct`, request),
  status: (organizationId: string, id: string, statusId: string) =>
    api.put(`${root}/organizations/${organizationId}/${id}/status`, { statusId }),
  invite: (organizationId: string, request: InvitationRequest) =>
    api.post<never, InvitationResult>(`${root}/organizations/${organizationId}/invitations`, request),
  invitations: (organizationId: string) => api.get<never, Invitation[]>(`${root}/organizations/${organizationId}/invitations`),
  revokeInvitation: (organizationId: string, id: string) => api.delete(`${root}/organizations/${organizationId}/invitations/${id}`),
  regenerateInvitation: (organizationId: string, id: string) =>
    api.post<never, InvitationResult>(`${root}/organizations/${organizationId}/invitations/${id}/regenerate`),
}
