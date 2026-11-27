export interface LookupType {
  id: string
  code: string
  name: string
  description: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}

export interface LookupValue {
  id: string
  lookupTypeId: string
  code: string
  label: string
  sortOrder: number
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}

export interface LookupTypeRequest {
  code: string
  name: string
  description: string | null
}
export interface LookupValueRequest {
  lookupTypeId: string
  code: string
  label: string
  sortOrder: number
}
