import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import ResidentListPage from './ResidentListPage'
import { residentApi } from '../api/residentApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
import { useAuthStore } from '../../auth/store/authStore'
vi.mock('../api/residentApi', () => ({ residentApi: { list: vi.fn() } }))
function renderPage() {
  const q = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={q}>
      <MemoryRouter>
        <ResidentListPage />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}
describe('ResidentListPage', () => {
  beforeEach(() => {
    useTenantContextStore.getState().setOrganization('o1')
    useTenantContextStore.getState().setCommunity('c1')
    useAuthStore.getState().login('t', new Date(Date.now() + 60000).toISOString(), {
      id: 'u',
      email: 'guard@dwar.local',
      roles: [],
      permissions: ['RESIDENTS_VIEW'],
    })
    vi.mocked(residentApi.list).mockResolvedValue({
      items: [
        {
          id: 'r1',
          userId: null,
          firstName: 'Rahul',
          lastName: 'Sharma',
          email: null,
          phone: null,
          residentTypeId: 't',
          scopeId: 's',
          organizationId: 'o1',
          communityId: 'c1',
          approvalStatus: 'PENDING',
          isActive: true,
        },
      ],
      totalCount: 1,
      page: 1,
      pageSize: 20,
    })
  })
  it('shows scoped residents and hides create without permission', async () => {
    renderPage()
    expect(await screen.findByText('Rahul Sharma')).toBeInTheDocument()
    expect(screen.getByText('Restricted')).toBeInTheDocument()
    expect(screen.queryByText('Register resident')).not.toBeInTheDocument()
    expect(residentApi.list).toHaveBeenCalledWith('o1', 'c1', 1, '')
  })
})
