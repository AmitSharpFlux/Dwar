import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import i18n from 'i18next'
import { authApi } from '../api/authApi'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { getApiErrorMessage } from '../../../api/apiClient'
import { t } from '../../../i18n'
import { LanguageSwitcher } from '../../../components/common/LanguageSwitcher/LanguageSwitcher'

/** Opened from the link in the reset / account-created email: choose a new password. */
export default function ResetPasswordPage() {
  const [params] = useSearchParams()
  const token = params.get('token') ?? ''
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [done, setDone] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    if (password !== confirmPassword) return setError('The passwords do not match.')
    setIsSubmitting(true)
    try {
      await authApi.resetPassword(token, password, i18n.language)
      setDone(true)
    } catch (requestError) {
      setError(getApiErrorMessage(requestError, 'This link is invalid or has expired. Ask for a new one.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className={`${ui.page} flex items-center justify-center p-6`}>
      <section className={`${ui.panel} w-full max-w-md p-8`}>
        <div className="flex items-center justify-between gap-3">
          <p className="text-sm font-semibold uppercase tracking-wider text-indigo-600">Dwar</p>
          <LanguageSwitcher />
        </div>
        <h1 className="mt-2 text-3xl font-bold">{t('Choose a new password')}</h1>
        {!token ? (
          <p role="alert" className="mt-6 rounded-lg bg-rose-50 p-4 text-sm text-rose-700">
            {t('This link is invalid or has expired. Ask for a new one.')}
          </p>
        ) : done ? (
          <div className="mt-6 space-y-5">
            <p role="status" className="rounded-lg bg-emerald-50 p-4 text-sm text-emerald-800">
              {t('Your password was changed. Sign in with the new password.')}
            </p>
            <Link className={`${ui.primaryButton} w-full`} to="/login">
              {t('Sign in')}
            </Link>
          </div>
        ) : (
          <form className="mt-8 space-y-5" onSubmit={handleSubmit}>
            <label className="block text-sm font-medium text-slate-700">
              {t('New password')}
              <Input
                className="mt-2"
                type="password"
                autoComplete="new-password"
                required
                minLength={8}
                maxLength={128}
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
              <span className="mt-1 block text-xs font-normal text-slate-500">{t('At least 8 characters.')}</span>
            </label>
            <label className="block text-sm font-medium text-slate-700">
              {t('Confirm new password')}
              <Input
                className="mt-2"
                type="password"
                autoComplete="new-password"
                required
                minLength={8}
                maxLength={128}
                value={confirmPassword}
                onChange={(e) => setConfirmPassword(e.target.value)}
              />
            </label>
            {error && (
              <p role="alert" className="rounded-lg bg-rose-50 p-3 text-sm text-rose-700">
                {t(error)}
              </p>
            )}
            <Button className="w-full" type="submit" disabled={isSubmitting}>
              {isSubmitting ? t('Saving…') : t('Save new password')}
            </Button>
          </form>
        )}
        <p className="mt-6 text-center text-sm">
          <Link className="font-medium text-indigo-600 hover:text-indigo-800" to="/forgot-password">
            {t('Ask for a new link')}
          </Link>
        </p>
      </section>
    </main>
  )
}
