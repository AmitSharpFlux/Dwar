import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import i18n from 'i18next'
import { authApi } from '../api/authApi'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { getApiErrorMessage } from '../../../api/apiClient'
import { t } from '../../../i18n'
import { LanguageSwitcher } from '../../../components/common/LanguageSwitcher/LanguageSwitcher'

/** Asks for a reset link by email. The answer is the same whether or not the address has an account. */
export default function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [sent, setSent] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setIsSubmitting(true)
    try {
      await authApi.forgotPassword(email.trim(), i18n.language)
      setSent(true)
    } catch (requestError) {
      setError(getApiErrorMessage(requestError, 'The request could not be completed.'))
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
        <h1 className="mt-2 text-3xl font-bold">{t('Forgot password?')}</h1>
        {sent ? (
          <div className="mt-6 space-y-4">
            <p role="status" className="rounded-lg bg-emerald-50 p-4 text-sm text-emerald-800">
              {t('If an account exists for {{email}}, we have sent a link to reset the password. Check your inbox and spam folder.', {
                email: email.trim(),
              })}
            </p>
            <p className="text-sm text-slate-600">{t('The link works for 1 hour.')}</p>
          </div>
        ) : (
          <>
            <p className="mt-2 text-sm text-slate-500">
              {t('Enter your account email and we will send you a link to choose a new password.')}
            </p>
            <form className="mt-8 space-y-5" onSubmit={handleSubmit}>
              <label className="block text-sm font-medium text-slate-700">
                {t('Email')}
                <Input
                  className="mt-2"
                  type="email"
                  autoComplete="email"
                  required
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                />
              </label>
              {error && (
                <p role="alert" className="rounded-lg bg-rose-50 p-3 text-sm text-rose-700">
                  {t(error)}
                </p>
              )}
              <Button className="w-full" type="submit" disabled={isSubmitting}>
                {isSubmitting ? t('Sending…') : t('Send reset link')}
              </Button>
            </form>
          </>
        )}
        <p className="mt-6 text-center text-sm">
          <Link className="font-medium text-indigo-600 hover:text-indigo-800" to="/login">
            {t('← Back to sign in')}
          </Link>
        </p>
      </section>
    </main>
  )
}
