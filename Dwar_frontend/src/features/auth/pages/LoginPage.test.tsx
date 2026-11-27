import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import LoginPage from './LoginPage'
import { authApi } from '../api/authApi'
import { useAuthStore } from '../store/authStore'
import { ToastProvider } from '../../../components/common/Toast/ToastProvider'

vi.mock('../api/authApi', () => ({ authApi: { login: vi.fn(), getCurrentUser: vi.fn() } }))

describe('LoginPage', () => {
  beforeEach(() => useAuthStore.getState().logout())

  it('logs in, loads the current user and follows the requested destination', async () => {
    vi.mocked(authApi.login).mockResolvedValue({ token: 'jwt', expiresAt: new Date(Date.now() + 60_000).toISOString() })
    vi.mocked(authApi.getCurrentUser).mockResolvedValue({
      id: '1',
      email: 'admin@dwar.local',
      roles: ['Admin'],
      permissions: ['USERS_VIEW'],
    })
    const user = userEvent.setup()
    render(
      <ToastProvider>
        <MemoryRouter initialEntries={[{ pathname: '/login', state: { from: '/users' } }]}>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/users" element={<p>Users page</p>} />
          </Routes>
        </MemoryRouter>
      </ToastProvider>,
    )
    await user.type(screen.getByLabelText('Email'), 'admin@dwar.local')
    await user.type(screen.getByLabelText('Password'), 'password')
    await user.click(screen.getByRole('button', { name: 'Sign in' }))
    expect(await screen.findByText('Users page')).toBeInTheDocument()
    expect(useAuthStore.getState().currentUser?.email).toBe('admin@dwar.local')
  })

  it('shows API login errors inline and as a toast', async () => {
    vi.mocked(authApi.login).mockRejectedValue(new Error('Invalid credentials.'))
    const user = userEvent.setup()
    render(
      <ToastProvider>
        <MemoryRouter>
          <LoginPage />
        </MemoryRouter>
      </ToastProvider>,
    )
    await user.type(screen.getByLabelText('Email'), 'user@dwar.local')
    await user.type(screen.getByLabelText('Password'), 'bad-password')
    await user.click(screen.getByRole('button', { name: 'Sign in' }))
    await waitFor(() => expect(screen.getAllByText('Invalid credentials.')).toHaveLength(2))
  })
})
