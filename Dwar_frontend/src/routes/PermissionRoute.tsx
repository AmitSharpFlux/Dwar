import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuthStore } from '../features/auth/store/authStore'

interface PermissionRouteProps {
  permissions: readonly string[]
}

export function PermissionRoute({ permissions }: PermissionRouteProps) {
  const hasPermission = useAuthStore((state) => state.hasPermission)
  const location = useLocation()
  return permissions.every(hasPermission) ? <Outlet /> : <Navigate to="/forbidden" replace state={{ from: location.pathname }} />
}
