import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { isTokenValid, useAuthStore } from '../features/auth/store/authStore'

export function ProtectedRoute() {
  const location = useLocation()
  const token = useAuthStore((state) => state.token)
  const expiresAt = useAuthStore((state) => state.expiresAt)

  return isTokenValid(token, expiresAt) ? <Outlet /> : <Navigate to="/login" replace state={{ from: location.pathname }} />
}
