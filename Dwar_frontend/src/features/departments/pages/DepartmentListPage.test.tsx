import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import DepartmentListPage from './DepartmentListPage'
import { departmentApi } from '../api/departmentApi'
import { useAuthStore } from '../../auth/store/authStore'
import { ToastProvider } from '../../../components/common/Toast/ToastProvider'
import { ConfirmDialogProvider } from '../../../components/common/ConfirmDialog/ConfirmDialogProvider'

vi.mock('../api/departmentApi', () => ({ departmentApi: { list: vi.fn(), deactivate: vi.fn() } }))

function renderPage() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <ToastProvider>
        <ConfirmDialogProvider>
          <MemoryRouter>
            <DepartmentListPage />
          </MemoryRouter>
        </ConfirmDialogProvider>
      </ToastProvider>
    </QueryClientProvider>,
  )
}

describe('DepartmentListPage', () => {
  beforeEach(() => {
    useAuthStore.getState().login('token', new Date(Date.now() + 60_000).toISOString(), {
      id: '1',
      email: 'reader@dwar.local',
      roles: ['Reader'],
      permissions: ['DEPARTMENTS_VIEW'],
    })
    vi.mocked(departmentApi.list).mockImplementation(async (page, pageSize) => ({
      items: [
        { id: String(page), code: `D${page}`, name: `Department ${page}`, sortOrder: page, isActive: true, createdAt: '', updatedAt: null },
      ],
      totalCount: 40,
      page,
      pageSize,
    }))
  })

  it('uses server-side debounced search and pagination', async () => {
    const user = userEvent.setup()
    renderPage()
    expect(await screen.findByText('Department 1')).toBeInTheDocument()
    await user.type(screen.getByLabelText('Search departments'), 'ops')
    await waitFor(() => expect(departmentApi.list).toHaveBeenCalledWith(1, 20, 'ops', false), { timeout: 1000 })
    await user.click(screen.getByRole('button', { name: 'Next' }))
    await waitFor(() => expect(departmentApi.list).toHaveBeenCalledWith(2, 20, 'ops', false))
  })

  it('hides mutation actions from a read-only user', async () => {
    renderPage()
    await screen.findByText('Department 1')
    expect(screen.queryByText('New department')).not.toBeInTheDocument()
    expect(screen.queryByText('Edit')).not.toBeInTheDocument()
    expect(screen.queryByText('Deactivate')).not.toBeInTheDocument()
  })

  it('renders an API error state', async () => {
    vi.mocked(departmentApi.list).mockRejectedValue(new Error('Department service unavailable'))
    renderPage()
    expect(await screen.findByRole('alert')).toHaveTextContent('Department service unavailable')
  })
})
