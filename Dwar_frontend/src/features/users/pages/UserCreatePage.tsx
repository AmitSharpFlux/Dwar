import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router-dom'
import { userApi } from '../api/userApi'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { ui } from '../../../design-system/tokens'
import { passwordRule } from '../../../validation/rules'
import i18n, { t } from '../../../i18n'

export default function UserCreatePage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { showSuccess, showError } = useToast()
  const [roleIds, setRoleIds] = useState<string[]>([])
  const create = useMutation({
    mutationFn: userApi.create,
    onSuccess: async (user) => {
      showSuccess(t('User created successfully.'))
      await queryClient.invalidateQueries({ queryKey: ['users'] })
      navigate(`/users/${user.id}`)
    },
    onError: (error) => showError(getApiErrorMessage(error)),
  })
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const password = String(form.get('password') ?? '')
    if (password !== String(form.get('confirmPassword') ?? '')) {
      showError(t('The passwords do not match.'))
      return
    }
    create.mutate({ email: String(form.get('email') ?? '').trim(), password, roleIds, language: i18n.language })
  }
  return (
    <section className="max-w-3xl">
      <Link className="text-sm font-semibold text-indigo-600" to="/users">
        {t('← Back to users')}
      </Link>
      <h1 className="mt-4 text-2xl font-bold">{t('Create user')}</h1>
      <p className="mt-1 text-sm text-slate-600">
        {t('Share the temporary password with the user securely; they sign in with their email.')}
      </p>
      <p className="mt-1 text-sm text-slate-600">
        {t('They also get an email with a link to choose their own password (valid for 72 hours).')}
      </p>
      <form className={`${ui.panel} mt-6 space-y-5 p-6`} onSubmit={submit}>
        <label className="block text-sm font-medium">
          {t('Email')}
          <Input className="mt-2" name="email" type="email" required maxLength={320} autoComplete="off" />
        </label>
        <label className="block text-sm font-medium">
          {t('Temporary password')}
          <Input
            className="mt-2"
            name="password"
            type="password"
            required
            minLength={passwordRule.minLength}
            maxLength={passwordRule.maxLength}
            autoComplete="new-password"
          />
        </label>
        <label className="block text-sm font-medium">
          {t('Confirm password')}
          <Input className="mt-2" name="confirmPassword" type="password" required autoComplete="new-password" />
        </label>
        <label className="block text-sm font-medium">
          {t('Roles (optional)')}
          <div className="mt-2">
            <SearchableDropdown
              dropdownKey="roles"
              multiple
              value={roleIds}
              onChange={(value) => setRoleIds(Array.isArray(value) ? value : [])}
              placeholder={t('Search active roles')}
            />
          </div>
        </label>
        <Button type="submit" disabled={create.isPending}>
          {create.isPending ? t('Creating…') : t('Create user')}
        </Button>
      </form>
    </section>
  )
}
