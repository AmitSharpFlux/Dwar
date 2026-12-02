import { useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { authApi } from '../api/authApi'
import { isTokenValid, useAuthStore } from '../store/authStore'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { permissions } from '../permissions'
import { t } from '../../../i18n'
import { LanguageSwitcher } from '../../../components/common/LanguageSwitcher/LanguageSwitcher'

export default function LoginPage() {
  const navigate = useNavigate()
  const location = useLocation()
  const token = useAuthStore((state) => state.token)
  const expiresAt = useAuthStore((state) => state.expiresAt)
  const storeLogin = useAuthStore((state) => state.login)
  const { showError, showSuccess } = useToast()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (isTokenValid(token, expiresAt))
    return <Navigate to={useAuthStore.getState().hasPermission(permissions.organizationsView) ? '/' : '/users'} replace />

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setIsSubmitting(true)
    try {
      const session = await authApi.login({ email, password })
      useAuthStore.setState({ token: session.token, expiresAt: session.expiresAt })
      const currentUser = await authApi.getCurrentUser()
      storeLogin(session.token, session.expiresAt, currentUser)
      showSuccess(t('Welcome, {{email}}. You are signed in.', { email: currentUser.email }))
      const destination =
        (location.state as { from?: string } | null)?.from ??
        (currentUser.permissions.includes(permissions.organizationsView) ? '/' : '/users')
      navigate(destination, { replace: true })
    } catch (requestError) {
      useAuthStore.getState().logout()
      const message = getApiErrorMessage(requestError, 'Unable to sign in.')
      setError(message)
      showError(message)
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className={`${ui.page} flex items-center justify-center p-6`}>
      <section className={`${ui.panel} w-full max-w-md p-8`}>
        <div className="flex items-center justify-between gap-3">
          <p className="text-sm font-semibold uppercase tracking-wider text-indigo-600">{t('Dwar administration')}</p>
          <LanguageSwitcher />
        </div>
        <h1 className="mt-2 text-3xl font-bold">{t('Sign in')}</h1>
        <p className="mt-2 text-sm text-slate-500">{t('Use your administrator account to continue.')}</p>
        <form className="mt-8 space-y-5" onSubmit={handleSubmit}>
          <label className="block text-sm font-medium text-slate-700">
            {t('Email')}
            <Input
              className="mt-2"
              type="email"
              autoComplete="email"
              required
              value={email}
              onChange={(event) => setEmail(event.target.value)}
            />
          </label>
          <label className="block text-sm font-medium text-slate-700">
            {t('Password')}
            <Input
              className="mt-2"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(event) => setPassword(event.target.value)}
            />
          </label>
          {error && (
            <p role="alert" className="rounded-lg bg-rose-50 p-3 text-sm text-rose-700">
              {t(error)}
            </p>
          )}
          <Button className="w-full" type="submit" disabled={isSubmitting}>
            {isSubmitting ? t('Signing in…') : t('Sign in')}
          </Button>
          <p className="text-center text-sm">
            <Link className="font-medium text-indigo-600 hover:text-indigo-800" to="/forgot-password">
              {t('Forgot password?')}
            </Link>
          </p>
        </form>
      </section>
    </main>
  )
}
