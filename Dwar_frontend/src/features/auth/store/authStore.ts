import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import type { CurrentUser } from '../types/auth.types'

interface AuthState {
  token: string | null
  expiresAt: string | null
  currentUser: CurrentUser | null
  login: (token: string, expiresAt: string, currentUser: CurrentUser) => void
  logout: () => void
  hasPermission: (permission: string) => boolean
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      token: null,
      expiresAt: null,
      currentUser: null,
      login: (token, expiresAt, currentUser) => set({ token, expiresAt, currentUser }),
      logout: () => set({ token: null, expiresAt: null, currentUser: null }),
      hasPermission: (permission) => get().currentUser?.permissions.includes(permission) ?? false,
    }),
    { name: 'dwar-auth' },
  ),
)

export function isTokenValid(token: string | null, expiresAt: string | null): boolean {
  if (!token || !expiresAt) return false
  return new Date(expiresAt).getTime() > Date.now()
}
