import { create } from 'zustand'
import { persist } from 'zustand/middleware'
interface ContextState {
  organizationId: string | null
  communityId: string | null
  setOrganization: (id: string | null) => void
  setCommunity: (id: string | null) => void
  clear: () => void
}
export const useTenantContextStore = create<ContextState>()(
  persist(
    (set) => ({
      organizationId: null,
      communityId: null,
      setOrganization: (id) => set({ organizationId: id, communityId: null }),
      setCommunity: (id) => set({ communityId: id }),
      clear: () => set({ organizationId: null, communityId: null }),
    }),
    { name: 'dwar-tenant-context' },
  ),
)
