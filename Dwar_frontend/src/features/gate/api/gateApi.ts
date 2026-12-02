import type { PagedResult } from '../../../api/api.types'
import { residentApiClient as apiClient } from '../../../api/apiClient'

export type VisitorType = 'GUEST' | 'DELIVERY' | 'CAB' | 'SERVICE'
export const visitorTypes: VisitorType[] = ['GUEST', 'DELIVERY', 'CAB', 'SERVICE']
export const visitStatuses = [
  'PENDING_APPROVAL',
  'APPROVED',
  'DENIED',
  'EXPIRED',
  'CHECKED_IN',
  'CHECKED_OUT',
  'AT_GATE',
  'COLLECTED',
] as const
export const helpCategories = ['MAID', 'COOK', 'DRIVER', 'NANNY', 'CAR_CLEANER', 'GARDENER', 'LAUNDRY', 'OTHER'] as const

export interface GateUnit {
  unitId: string
  communityId: string
  organizationId: string
  unitNumber: string
  buildingName: string | null
  label: string
  appResidents: number
}

export interface GateVisit {
  id: string
  unitId: string
  unitLabel: string
  visitorType: VisitorType
  visitorName: string
  visitorPhone: string | null
  company: string | null
  vehicleNumber: string | null
  guestCount: number
  status: (typeof visitStatuses)[number]
  source: 'WALK_IN' | 'PRE_APPROVED'
  passId: string | null
  requestedAt: string
  decidedAt: string | null
  decisionNote: string | null
  checkedInAt: string | null
  checkedOutAt: string | null
  collectedAt: string | null
  overstaying: boolean
  residentsNotified: number
  /** Signed link to the photo the guard took. */
  photoUrl: string | null
}

export interface GatePass {
  id: string
  unitId: string
  unitLabel: string
  visitorType: VisitorType
  visitorName: string
  visitorPhone: string | null
  company: string | null
  code: string
  validFrom: string
  validUntil: string
  maxEntries: number
  usedEntries: number
  status: 'ACTIVE' | 'UPCOMING' | 'EXPIRED' | 'USED' | 'CANCELLED'
}

export interface DailyHelp {
  id: string
  name: string
  phone: string | null
  category: string
  passcode: string
  units: { unitId: string; label: string }[]
  isInside: boolean
  lastCheckIn: string | null
  isActive: boolean
  photoUrl: string | null
}

export interface Attendance {
  id: string
  dailyHelpId: string
  dailyHelpName: string
  category: string
  checkedInAt: string
  checkedOutAt: string | null
}

export interface Vehicle {
  id: string
  unitId: string
  unitLabel: string
  registrationNumber: string
  vehicleType: string
  description: string | null
}

export interface GateAlert {
  id: string
  unitId: string | null
  unitLabel: string | null
  alertType: string
  message: string | null
  status: 'OPEN' | 'ACKNOWLEDGED' | 'RESOLVED'
  raisedAt: string
  acknowledgedAt: string | null
  resolvedAt: string | null
}

export interface CodeMatch {
  kind: 'PASS' | 'DAILY_HELP' | 'PARCEL'
  pass: GatePass | null
  dailyHelp: DailyHelp | null
  parcel: GateVisit | null
}

export interface Scope {
  organizationId: string
  communityId: string
}

export interface WalkInInput extends Scope {
  unitId: string
  visitorType: VisitorType
  visitorName: string
  visitorPhone?: string
  company?: string
  vehicleNumber?: string
  guestCount: number
  leaveAtGate: boolean
  /** Id from the upload (purpose VISITOR_PHOTO). */
  photoFileId?: string
}

export interface HelperInput extends Scope {
  name: string
  phone?: string
  category: string
  unitIds: string[]
  /** New photo (upload id); leave empty to keep the current one. */
  photoFileId?: string
  removePhoto?: boolean
}

export interface VisitLogFilter {
  status?: string
  visitorType?: string
  from?: string
  to?: string
  search?: string
  page: number
}

const root = '/api/resident/gate'
const clean = <T extends object>(o: T) => Object.fromEntries(Object.entries(o).filter(([, v]) => v !== '' && v !== undefined && v !== null))

export const gateApi = {
  units: (s: Scope, search: string) =>
    apiClient.get<never, PagedResult<GateUnit>>(`${root}/units`, { params: { ...s, search: search || undefined, pageSize: 20 } }),
  active: (s: Scope) => apiClient.get<never, GateVisit[]>(`${root}/visits/active`, { params: s }),
  walkIn: (input: WalkInInput) => apiClient.post<never, GateVisit>(`${root}/visits`, clean(input)),
  checkIn: (id: string, s: Scope, confirmedByPhone = false) =>
    apiClient.post<never, GateVisit>(`${root}/visits/${id}/check-in`, { ...s, confirmedByPhone }),
  checkOut: (id: string, s: Scope) => apiClient.post<never, GateVisit>(`${root}/visits/${id}/check-out`, s),
  collect: (id: string, s: Scope, code: string) => apiClient.post<never, GateVisit>(`${root}/visits/${id}/collect`, { ...s, code }),
  verifyCode: (s: Scope, code: string) => apiClient.post<never, CodeMatch>(`${root}/verify-code`, { ...s, code }),
  passCheckIn: (id: string, s: Scope, guestCount: number) =>
    apiClient.post<never, GateVisit>(`${root}/passes/${id}/check-in`, { ...s, guestCount }),
  toggleHelp: (id: string, s: Scope) =>
    apiClient.post<never, { item: DailyHelp; action: 'entered' | 'left' }>(`${root}/daily-help/${id}/attendance`, s),
  helpersInside: (s: Scope) => apiClient.get<never, DailyHelp[]>(`${root}/daily-help/inside`, { params: s }),
  vehicleLookup: (s: Scope, number: string) => apiClient.get<never, PagedResult<Vehicle>>(`${root}/vehicles`, { params: { ...s, number } }),
  openAlerts: (s: Scope) => apiClient.get<never, PagedResult<GateAlert>>(`${root}/alerts`, { params: s }),
  acknowledge: (id: string, s: Scope) => apiClient.post<never, GateAlert>(`${root}/alerts/${id}/acknowledge`, s),
  resolve: (id: string, s: Scope) => apiClient.post<never, GateAlert>(`${root}/alerts/${id}/resolve`, s),

  visitLog: (s: Scope, f: VisitLogFilter) =>
    apiClient.get<never, PagedResult<GateVisit>>(`${root}/visits`, { params: clean({ ...s, ...f, pageSize: 20 }) }),
  passes: (s: Scope, activeOnly: boolean, page: number) =>
    apiClient.get<never, PagedResult<GatePass>>(`${root}/passes`, { params: { ...s, activeOnly, page, pageSize: 20 } }),
  helpers: (s: Scope, search: string, includeInactive: boolean, page: number) =>
    apiClient.get<never, PagedResult<DailyHelp>>(`${root}/daily-help`, {
      params: clean({ ...s, search, includeInactive, page, pageSize: 20 }),
    }),
  createHelper: (input: HelperInput) => apiClient.post<never, DailyHelp>(`${root}/daily-help`, clean(input)),
  updateHelper: (id: string, input: HelperInput) => apiClient.put<never, DailyHelp>(`${root}/daily-help/${id}`, clean(input)),
  deactivateHelper: (id: string, s: Scope) => apiClient.delete<never, DailyHelp>(`${root}/daily-help/${id}`, { params: s }),
  reactivateHelper: (id: string, s: Scope) => apiClient.post<never, DailyHelp>(`${root}/daily-help/${id}/reactivate`, null, { params: s }),
  attendance: (s: Scope, dailyHelpId: string | undefined, date: string | undefined, page: number) =>
    apiClient.get<never, PagedResult<Attendance>>(`${root}/attendance`, { params: clean({ ...s, dailyHelpId, date, page, pageSize: 20 }) }),
  vehicles: (s: Scope, number: string, page: number) =>
    apiClient.get<never, PagedResult<Vehicle>>(`${root}/vehicles/registry`, { params: clean({ ...s, number, page, pageSize: 20 }) }),
  alertHistory: (s: Scope, page: number) =>
    apiClient.get<never, PagedResult<GateAlert>>(`${root}/alerts/history`, { params: { ...s, page, pageSize: 20 } }),
}
