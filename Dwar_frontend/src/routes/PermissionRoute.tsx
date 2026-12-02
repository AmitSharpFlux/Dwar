import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuthStore } from '../features/auth/store/authStore'

interface PermissionRouteProps {
  permissions: readonly string[]
  /** Allow when the user has any one of the permissions (default: all of them). */
  any?: boolean
}

export function PermissionRoute({ permissions, any = false }: PermissionRouteProps) {
  const hasPermission = useAuthStore((state) => state.hasPermission)
  const location = useLocation()
  const allowed = any ? permissions.some(hasPermission) : permissions.every(hasPermission)
  return allowed ? <Outlet /> : <Navigate to="/forbidden" replace state={{ from: location.pathname }} />
}
