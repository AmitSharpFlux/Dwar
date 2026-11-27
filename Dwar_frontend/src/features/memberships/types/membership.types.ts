export interface Membership {
  id: string
  scopeType: string
  scopeId: string
  userId: string
  roleId: string
  statusId: string
  status: string
  createdAt: string
}
export interface MembershipStatus {
  id: string
  code: string
  name: string
}
export interface DirectMembershipRequest {
  userId: string
  roleId: string
}
export interface InvitationRequest {
  email: string
  roleId: string
  communityId?: string | null
  expiresInDays: number
}
export interface InvitationResult {
  id: string
  token: string
  expiresAt: string
}
export interface Invitation {
  id: string
  email: string
  roleId: string
  communityId: string | null
  status: 'Pending' | 'Accepted' | 'Expired' | 'Revoked'
  expiresAt: string
  acceptedAt: string | null
  createdAt: string
}
