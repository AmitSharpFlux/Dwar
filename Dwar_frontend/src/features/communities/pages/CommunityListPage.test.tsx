import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import CommunityListPage from './CommunityListPage'
import { communityApi } from '../api/communityApi'
import { useAuthStore } from '../../auth/store/authStore'
import { ToastProvider } from '../../../components/common/Toast/ToastProvider'
import { ConfirmDialogProvider } from '../../../components/common/ConfirmDialog/ConfirmDialogProvider'
vi.mock('../api/communityApi', () => ({ communityApi: { list: vi.fn(), deactivate: vi.fn() } }))
function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <ToastProvider>
        <ConfirmDialogProvider>
          <MemoryRouter>
            <CommunityListPage />
          </MemoryRouter>
        </ConfirmDialogProvider>
      </ToastProvider>
    </QueryClientProvider>,
  )
}
describe('CommunityListPage', () => {
  beforeEach(() => {
    useAuthStore.getState().login('token', new Date(Date.now() + 60000).toISOString(), {
      id: '1',
      email: 'reader@dwar.local',
      roles: ['Reader'],
      permissions: ['COMMUNITIES_VIEW'],
    })
    vi.mocked(communityApi.list).mockResolvedValue({
      items: [
        {
          id: 'c1',
          organizationId: 'o1',
          organizationName: 'Acme',
          code: 'GREEN',
          name: 'Green Community',
          description: null,
          isActive: true,
          createdAt: '',
          updatedAt: null,
        },
      ],
      totalCount: 1,
      page: 1,
      pageSize: 20,
    })
  })
  it('renders only tenant-scoped API results and hides mutations for a reader', async () => {
    renderPage()
    expect(await screen.findByText('Green Community')).toBeInTheDocument()
    expect(screen.getByText('Acme')).toBeInTheDocument()
    expect(screen.queryByText('New community')).not.toBeInTheDocument()
    expect(screen.queryByText('Edit')).not.toBeInTheDocument()
    expect(screen.queryByText('Deactivate')).not.toBeInTheDocument()
    expect(communityApi.list).toHaveBeenCalledWith(1, 20, '', undefined, false)
  })
})
