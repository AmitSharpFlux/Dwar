import type { PagedResult } from '../../../api/api.types'
import { residentApiClient as apiClient } from '../../../api/apiClient'

export const paymentMethods = ['CASH', 'UPI', 'BANK_TRANSFER', 'CHEQUE', 'CARD', 'OTHER'] as const
export type PaymentMethod = (typeof paymentMethods)[number]
export const lateFeeTypes = ['NONE', 'FIXED', 'PERCENT'] as const

export interface Scope {
  organizationId: string
  communityId: string
}

export interface BillingSettings {
  ratePerSqFt: number
  billingDay: number
  dueDays: number
  autoGenerate: boolean
  lateFeeType: (typeof lateFeeTypes)[number]
  lateFeeValue: number
  lateFeeGraceDays: number
  reminderDaysBefore: number
  reminderEveryDays: number
  paymentInstructions: string | null
  societyName: string | null
  societyAddress: string | null
  isConfigured: boolean
}

export type BillStatus = 'ISSUED' | 'PARTIALLY_PAID' | 'PAID' | 'CANCELLED'

export interface Bill {
  id: string
  number: string
  unitId: string
  unitLabel: string
  period: string
  billDate: string
  dueDate: string
  areaSqFt: number
  ratePerSqFt: number
  total: number
  amountPaid: number
  balance: number
  status: BillStatus
  overdue: boolean
  lateFeeApplied: boolean
  paidOn: string | null
  pdfUrl: string | null
}

export interface Payment {
  id: string
  billId: string
  billNumber: string
  unitId: string
  unitLabel: string
  receiptNumber: string
  amount: number
  paidOn: string
  method: PaymentMethod
  reference: string | null
  note: string | null
  isVoided: boolean
  voidReason: string | null
  receiptUrl: string | null
}

export interface BillDetail {
  bill: Bill
  lines: { kind: 'MAINTENANCE' | 'LATE_FEE'; description: string; amount: number }[]
  payments: Payment[]
  cancelReason: string | null
  paymentInstructions: string | null
}

export interface BillingSummary {
  period: string
  bills: number
  paidBills: number
  billed: number
  collectedThisPeriod: number
  outstandingAll: number
  overdueBills: number
  overdueAmount: number
}

export interface GeneratePreview {
  period: string
  flats: number
  toBill: number
  alreadyBilled: number
  missingArea: string[]
  totalAmount: number
  settingsReady: boolean
}

export interface DuesRow {
  unitId: string
  unitLabel: string
  unpaidBills: number
  balance: number
  oldestDue: string
  overdue: boolean
}

export interface BillFilter {
  period?: string
  status?: string
  search?: string
  page: number
}

export interface NewPayment {
  amount: number
  paidOn: string
  method: PaymentMethod
  reference?: string
  note?: string
}

const root = '/api/resident/billing'
const clean = <T extends object>(o: T) => Object.fromEntries(Object.entries(o).filter(([, v]) => v !== '' && v !== undefined && v !== null))

export const billingApi = {
  settings: (s: Scope) => apiClient.get<never, BillingSettings>(`${root}/settings`, { params: s }),
  saveSettings: (s: Scope, settings: Omit<BillingSettings, 'isConfigured'>) =>
    apiClient.put<never, BillingSettings>(`${root}/settings`, { ...s, ...settings }),
  summary: (s: Scope, period: string) => apiClient.get<never, BillingSummary>(`${root}/summary`, { params: { ...s, period } }),
  preview: (s: Scope, period: string) => apiClient.get<never, GeneratePreview>(`${root}/generate/preview`, { params: { ...s, period } }),
  generate: (s: Scope, period: string) =>
    apiClient.post<never, { created: number; alreadyBilled: number; missingArea: string[]; totalAmount: number }>(`${root}/generate`, {
      ...s,
      period,
    }),
  bills: (s: Scope, f: BillFilter) =>
    apiClient.get<never, PagedResult<Bill>>(`${root}/bills`, { params: clean({ ...s, ...f, pageSize: 20 }) }),
  bill: (id: string, s: Scope) => apiClient.get<never, BillDetail>(`${root}/bills/${id}`, { params: s }),
  pay: (id: string, s: Scope, p: NewPayment) => apiClient.post<never, BillDetail>(`${root}/bills/${id}/payments`, clean({ ...s, ...p })),
  cancel: (id: string, s: Scope, reason: string) => apiClient.post<never, BillDetail>(`${root}/bills/${id}/cancel`, { ...s, reason }),
  waiveLateFee: (id: string, s: Scope) => apiClient.post<never, BillDetail>(`${root}/bills/${id}/waive-late-fee`, s),
  voidPayment: (id: string, s: Scope, reason: string) => apiClient.post<never, BillDetail>(`${root}/payments/${id}/void`, { ...s, reason }),
  payments: (s: Scope, period: string | undefined, page: number) =>
    apiClient.get<never, PagedResult<Payment>>(`${root}/payments`, { params: clean({ ...s, period, page, pageSize: 20 }) }),
  dues: (s: Scope) => apiClient.get<never, DuesRow[]>(`${root}/dues`, { params: s }),
}
