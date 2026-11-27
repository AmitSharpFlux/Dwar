import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AdminLayout } from './AdminLayout'
import { useAuthStore } from '../../../features/auth/store/authStore'
import { getDropdownItems } from '../SearchableDropdown/dropdownApi'
vi.mock('../SearchableDropdown/dropdownApi', () => ({ getDropdownItems: vi.fn() }))
function renderLayout() {
  vi.mocked(getDropdownItems).mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 20 })
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={['/']}>
        <Routes>
          <Route element={<AdminLayout />}>
            <Route index element={<p>Home content</p>} />
          </Route>
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>,
  )
}
describe('AdminLayout', () => {
  beforeEach(() =>
    useAuthStore.getState().login('token', new Date(Date.now() + 60000).toISOString(), {
      id: '1',
      email: 'operator@dwar.local',
      roles: ['Operator'],
      permissions: ['ORGANIZATIONS_VIEW'],
    }),
  )
  it('shows only navigation allowed by permissions', () => {
    renderLayout()
    expect(screen.getByRole('link', { name: 'Dashboard' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Organizations' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Users' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Memberships' })).not.toBeInTheDocument()
  })
  it('opens and closes responsive mobile navigation', async () => {
    const user = userEvent.setup()
    renderLayout()
    await user.click(screen.getByRole('button', { name: 'Open side menu' }))
    expect(screen.getByRole('button', { name: 'Close side menu' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Close side menu' }))
    expect(screen.queryByRole('button', { name: 'Close side menu' })).not.toBeInTheDocument()
  })
})
