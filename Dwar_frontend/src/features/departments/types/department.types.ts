export interface Department {
  id: string
  code: string
  name: string
  sortOrder: number
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}

export interface DepartmentRequest {
  code: string
  name: string
  sortOrder: number
}
