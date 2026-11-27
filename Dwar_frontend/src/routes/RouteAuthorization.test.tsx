import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'
import { ProtectedRoute } from './ProtectedRoute'
import { PermissionRoute } from './PermissionRoute'
import { useAuthStore } from '../features/auth/store/authStore'

describe('route authorization', () => {
  beforeEach(() => useAuthStore.getState().logout())

  it('redirects an unauthenticated user to login', () => {
    render(
      <MemoryRouter initialEntries={['/secure']}>
        <Routes>
          <Route path="/login" element={<p>Login page</p>} />
          <Route element={<ProtectedRoute />}>
            <Route path="/secure" element={<p>Secure page</p>} />
          </Route>
        </Routes>
      </MemoryRouter>,
    )
    expect(screen.getByText('Login page')).toBeInTheDocument()
  })

  it('allows a valid session and rejects a missing permission', () => {
    useAuthStore.getState().login('token', new Date(Date.now() + 60_000).toISOString(), {
      id: '1',
      email: 'reader@dwar.local',
      roles: ['Reader'],
      permissions: ['DEPARTMENTS_VIEW'],
    })
    render(
      <MemoryRouter initialEntries={['/edit']}>
        <Routes>
          <Route path="/forbidden" element={<p>Forbidden page</p>} />
          <Route element={<ProtectedRoute />}>
            <Route element={<PermissionRoute permissions={['DEPARTMENTS_UPDATE']} />}>
              <Route path="/edit" element={<p>Edit department</p>} />
            </Route>
          </Route>
        </Routes>
      </MemoryRouter>,
    )
    expect(screen.getByText('Forbidden page')).toBeInTheDocument()
  })
})
