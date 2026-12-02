export const identityEndpoints = {
  login: '/api/identity/auth/login',
  forgotPassword: '/api/identity/auth/forgot-password',
  resetPassword: '/api/identity/auth/reset-password',
  currentUser: '/api/identity/users/me',
  users: '/api/identity/users',
  user: (id: string) => `/api/identity/users/${id}`,
  userRoles: (id: string) => `/api/identity/users/${id}/roles`,
  userRole: (id: string, roleId: string) => `/api/identity/users/${id}/roles/${roleId}`,
  roles: '/api/identity/roles',
  role: (id: string) => `/api/identity/roles/${id}`,
  rolePermissions: (id: string) => `/api/identity/roles/${id}/permissions`,
  rolePermission: (id: string, permissionId: string) => `/api/identity/roles/${id}/permissions/${permissionId}`,
  permissions: '/api/identity/permissions',
  dropdown: (key: string) => `/api/identity/dropdowns/${encodeURIComponent(key)}`,
} as const

export const masterDataEndpoints = {
  dropdown: (key: string) => `/api/masterdata/dropdowns/${encodeURIComponent(key)}`,
  departments: '/api/masterdata/departments',
  department: (id: string) => `/api/masterdata/departments/${id}`,
  lookupTypes: '/api/masterdata/lookup-types',
  lookupType: (id: string) => `/api/masterdata/lookup-types/${id}`,
  lookupValues: '/api/masterdata/lookup-values',
  lookupValue: (id: string) => `/api/masterdata/lookup-values/${id}`,
} as const

export const organizationEndpoints = {
  organizations: '/api/organization/organizations',
  organization: (id: string) => `/api/organization/organizations/${id}`,
  organizationDropdown: '/api/organization/dropdowns/organizations',
  communities: '/api/organization/communities',
  community: (id: string) => `/api/organization/communities/${id}`,
} as const
