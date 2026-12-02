import type { PagedResult } from '../../../api/api.types'
import { residentApiClient as apiClient } from '../../../api/apiClient'

export const ticketCategories = [
  'PLUMBING',
  'ELECTRICAL',
  'CARPENTRY',
  'LIFT',
  'WATER_SUPPLY',
  'CLEANING',
  'PEST_CONTROL',
  'SECURITY',
  'PARKING',
  'NOISE',
  'COMMON_AREA',
  'OTHER',
] as const
export const ticketPriorities = ['LOW', 'NORMAL', 'HIGH', 'URGENT'] as const
export const ticketStatuses = ['OPEN', 'IN_PROGRESS', 'ON_HOLD', 'RESOLVED', 'CLOSED', 'CANCELLED'] as const
export type TicketStatus = (typeof ticketStatuses)[number]
export type TicketPriority = (typeof ticketPriorities)[number]

export interface Ticket {
  id: string
  number: number
  organizationId: string
  communityId: string
  unitId: string | null
  unitLabel: string
  isCommonArea: boolean
  category: string
  title: string
  priority: TicketPriority
  status: TicketStatus
  raisedByName: string
  assignedTo: string | null
  assignedToName: string | null
  createdAt: string
  dueAt: string
  overdue: boolean
  resolvedAt: string | null
  closedAt: string | null
  reopenCount: number
  rating: number | null
  ratingComment: string | null
  lastActivityAt: string
}

export interface Attachment {
  id: string
  fileName: string
  contentType: string
  sizeBytes: number
  url: string
}

export interface TicketUpdate {
  id: string
  kind: 'CREATED' | 'COMMENT' | 'STATUS' | 'ASSIGNED' | 'PRIORITY' | 'RATED'
  authorName: string
  byStaff: boolean
  body: string | null
  fromValue: string | null
  toValue: string | null
  isInternal: boolean
  createdAt: string
  attachments: Attachment[]
}

export interface TicketActions {
  canComment: boolean
  canAddInternalNote: boolean
  canAssign: boolean
  canChangePriority: boolean
  nextStatuses: TicketStatus[]
}

export interface TicketDetail {
  ticket: Ticket
  description: string
  attachments: Attachment[]
  updates: TicketUpdate[]
  actions: TicketActions
}

export interface HelpdeskSummary {
  open: number
  inProgress: number
  onHold: number
  overdue: number
  unassigned: number
  resolvedLast30Days: number
  averageRating: number | null
  averageResolutionHours: number | null
}

export interface StaffMember {
  userId: string
  label: string
}

export interface Scope {
  organizationId: string
  communityId: string
}

export interface TicketFilter {
  status?: string
  category?: string
  priority?: string
  assigned?: string
  overdueOnly?: boolean
  search?: string
  page: number
}

export interface NewTicket extends Scope {
  unitId?: string
  isCommonArea: boolean
  category: string
  title: string
  description: string
  priority: TicketPriority
  attachmentFileIds: string[]
}

const root = '/api/resident/helpdesk'
const clean = <T extends object>(o: T) =>
  Object.fromEntries(Object.entries(o).filter(([, v]) => v !== '' && v !== undefined && v !== null && v !== false))

export const helpdeskApi = {
  summary: (s: Scope) => apiClient.get<never, HelpdeskSummary>(`${root}/summary`, { params: s }),
  list: (s: Scope, f: TicketFilter) =>
    apiClient.get<never, PagedResult<Ticket>>(`${root}/tickets`, { params: clean({ ...s, ...f, pageSize: 20 }) }),
  get: (id: string, s: Scope) => apiClient.get<never, TicketDetail>(`${root}/tickets/${id}`, { params: s }),
  create: (input: NewTicket) => apiClient.post<never, TicketDetail>(`${root}/tickets`, input),
  assign: (id: string, s: Scope, assigneeUserId: string | null) =>
    apiClient.post<never, TicketDetail>(`${root}/tickets/${id}/assign`, { ...s, assigneeUserId }),
  status: (id: string, s: Scope, status: string, note?: string) =>
    apiClient.post<never, TicketDetail>(`${root}/tickets/${id}/status`, { ...s, status, note: note || undefined }),
  priority: (id: string, s: Scope, priority: string) =>
    apiClient.post<never, TicketDetail>(`${root}/tickets/${id}/priority`, { ...s, priority }),
  comment: (id: string, s: Scope, body: string, internal: boolean, attachmentFileIds: string[]) =>
    apiClient.post<never, TicketDetail>(`${root}/tickets/${id}/comments`, { ...s, body, internal, attachmentFileIds }),
  staff: (s: Scope) => apiClient.get<never, StaffMember[]>(`${root}/staff`, { params: s }),
}
