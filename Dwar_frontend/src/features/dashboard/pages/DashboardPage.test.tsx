import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import DashboardPage from './DashboardPage'
import { dashboardApi } from '../api/dashboardApi'
import { useTenantContextStore } from '../store/tenantContextStore'
vi.mock('../api/dashboardApi', () => ({ dashboardApi: { summary: vi.fn() } }))
function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter>
        <DashboardPage />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}
describe('DashboardPage', () => {
  beforeEach(() => {
    useTenantContextStore.getState().clear()
    vi.clearAllMocks()
  })
  it('shows an empty context state without requesting fake metrics', () => {
    renderPage()
    expect(screen.getByText('Select an organization')).toBeInTheDocument()
    expect(dashboardApi.summary).not.toHaveBeenCalled()
  })
  it('renders real API summary for selected context', async () => {
    useTenantContextStore.getState().setOrganization('o1')
    vi.mocked(dashboardApi.summary).mockResolvedValue({
      organizationId: 'o1',
      organizationName: 'Acme',
      communityId: null,
      communityName: null,
      activeCommunityCount: 3,
      activeMembershipCount: 8,
    })
    renderPage()
    expect(await screen.findByText('Acme')).toBeInTheDocument()
    expect(screen.getByText('3')).toBeInTheDocument()
    expect(screen.getByText('8')).toBeInTheDocument()
  })
  it('renders API failure state', async () => {
    useTenantContextStore.getState().setOrganization('o1')
    vi.mocked(dashboardApi.summary).mockRejectedValue(new Error('Server unavailable'))
    renderPage()
    expect(await screen.findByRole('alert')).toHaveTextContent('Server unavailable')
  })
})
