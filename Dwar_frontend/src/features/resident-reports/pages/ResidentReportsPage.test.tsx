import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import ResidentReportsPage from './ResidentReportsPage'
import { residentReportApi } from '../api/residentReportApi'
import { useTenantContextStore } from '../../dashboard/store/tenantContextStore'
vi.mock('../api/residentReportApi', () => ({ residentReportApi: { community: vi.fn() } }))
function renderPage() {
  return render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <ResidentReportsPage />
    </QueryClientProvider>,
  )
}
describe('ResidentReportsPage', () => {
  beforeEach(() => {
    useTenantContextStore.getState().setOrganization('o')
    useTenantContextStore.getState().setCommunity('c')
  })
  it('renders API failure without fake metrics', async () => {
    vi.mocked(residentReportApi.community).mockRejectedValue(new Error('Unavailable'))
    renderPage()
    expect(await screen.findByRole('alert')).toHaveTextContent('Unavailable')
  })
  it('renders server aggregates', async () => {
    vi.mocked(residentReportApi.community).mockResolvedValue({
      totalUnits: 3,
      occupiedUnits: 2,
      vacantUnits: 1,
      activeResidents: 4,
      pendingApprovals: 1,
      owners: 2,
      tenants: 2,
      residentsByBuilding: [],
    })
    renderPage()
    expect(await screen.findByText('3')).toBeInTheDocument()
    expect(screen.getByText('Active residents')).toBeInTheDocument()
  })
})
