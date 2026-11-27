import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { SearchableDropdown } from '../../../components/common/SearchableDropdown/SearchableDropdown'
import { Button } from '../../../design-system/components/Button'
import { Input } from '../../../design-system/components/Input'
import { ui } from '../../../design-system/tokens'
import { membershipApi } from '../api/membershipApi'
import { useToast } from '../../../components/common/Toast/useToast'
import { getApiErrorMessage } from '../../../api/apiClient'
import { getDropdownItemsByIds } from '../../../components/common/SearchableDropdown/dropdownApi'
import { useConfirm } from '../../../components/common/ConfirmDialog/useConfirm'
import type { InvitationResult } from '../types/membership.types'
import { t } from '../../../i18n'
import { currentLocale } from '../../../i18n'
export default function MembershipPage() {
  const [org, setOrg] = useState<string | null>(null)
  const [user, setUser] = useState<string | null>(null)
  const [role, setRole] = useState<string | null>(null)
  const [community, setCommunity] = useState<string | null>(null)
  const [mode, setMode] = useState<'direct' | 'invite'>('direct')
  const [result, setResult] = useState<InvitationResult | null>(null)
  const confirm = useConfirm()
  const toast = useToast()
  const qc = useQueryClient()
  const statuses = useQuery({ queryKey: ['membership-statuses'], queryFn: membershipApi.statuses })
  const members = useQuery({ queryKey: ['memberships', org], queryFn: () => membershipApi.list(org!), enabled: !!org })
  const invitations = useQuery({ queryKey: ['invitations', org], queryFn: () => membershipApi.invitations(org!), enabled: !!org })
  const userIds = [...new Set(members.data?.map((m) => m.userId) ?? [])]
  const roleIds = [...new Set([...(members.data?.map((m) => m.roleId) ?? []), ...(invitations.data?.map((i) => i.roleId) ?? [])])]
  const userLabels = useQuery({
    meta: { silent: true },
    queryKey: ['membership-user-labels', userIds.join(',')],
    queryFn: () => getDropdownItemsByIds('users', userIds),
    enabled: userIds.length > 0,
  })
  const roleLabels = useQuery({
    meta: { silent: true },
    queryKey: ['membership-role-labels', roleIds.join(',')],
    queryFn: () => getDropdownItemsByIds('roles', roleIds),
    enabled: roleIds.length > 0,
  })
  const revoke = useMutation({
    mutationFn: (id: string) => membershipApi.revokeInvitation(org!, id),
    onSuccess: async () => {
      toast.showSuccess(t('Invitation revoked.'))
      await qc.invalidateQueries({ queryKey: ['invitations', org] })
    },
    onError: (e) => toast.showError(getApiErrorMessage(e)),
  })
  const regenerate = useMutation({
    mutationFn: (id: string) => membershipApi.regenerateInvitation(org!, id),
    onSuccess: async (invitation) => {
      setResult(invitation)
      toast.showSuccess(t('New invitation link created. The previous one no longer works.'))
      await qc.invalidateQueries({ queryKey: ['invitations', org] })
    },
    onError: (e) => toast.showError(getApiErrorMessage(e)),
  })
  async function revokeInvitation(id: string, email: string) {
    if (
      await confirm({
        title: t('Revoke invitation?'),
        message: t('The invitation for {{email}} will stop working.', { email }),
        confirmLabel: t('Revoke'),
        variant: 'danger',
      })
    )
      revoke.mutate(id)
  }
  const userName = (id: string) => userLabels.data?.items.find((x) => x.value === id)?.label ?? id
  const roleName = (id: string) => roleLabels.data?.items.find((x) => x.value === id)?.label ?? id
  const changeStatus = useMutation({
    mutationFn: ({ id, statusId }: { id: string; statusId: string }) => membershipApi.status(org!, id, statusId),
    onSuccess: async () => {
      toast.showSuccess(t('Membership status updated.'))
      await qc.invalidateQueries({ queryKey: ['memberships', org] })
    },
    onError: (e) => toast.showError(getApiErrorMessage(e)),
  })
  const save = useMutation({
    mutationFn: async (form: FormData) => {
      if (!org || !role) throw new Error(t('Select organization and role.'))
      if (mode === 'direct') {
        if (!user) throw new Error(t('Select a user.'))
        return community
          ? membershipApi.directCommunity(org, community, { userId: user, roleId: role })
          : membershipApi.direct(org, { userId: user, roleId: role })
      }
      const invitation = await membershipApi.invite(org, {
        email: String(form.get('email')),
        roleId: role,
        communityId: community,
        expiresInDays: 7,
      })
      setResult(invitation)
      return invitation
    },
    onSuccess: async () => {
      toast.showSuccess(mode === 'direct' ? 'Membership assigned.' : 'Invitation created.')
      await qc.invalidateQueries({ queryKey: ['memberships', org] })
      await qc.invalidateQueries({ queryKey: ['invitations', org] })
    },
    onError: (e) => toast.showError(getApiErrorMessage(e)),
  })
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    save.mutate(new FormData(e.currentTarget))
  }
  return (
    <section>
      <h1 className="text-2xl font-bold">{t('Memberships')}</h1>
      <p className="mt-1 text-sm text-slate-600">{t('Manage organization and community access with scoped roles.')}</p>
      <div className={`${ui.panel} mt-6 space-y-5 p-6`}>
        <label className="block text-sm font-medium">
          {t('Organization')}
          <div className="mt-2">
            <SearchableDropdown
              dropdownKey="organizations"
              value={org}
              onChange={(v) => {
                setOrg(typeof v === 'string' ? v : null)
                setCommunity(null)
              }}
              placeholder={t('Search organizations')}
            />
          </div>
        </label>
        {org && (
          <label className="block text-sm font-medium">
            {t('Community (optional)')}
            <div className="mt-2">
              <SearchableDropdown
                dropdownKey={`communities:${org}`}
                value={community}
                onChange={(v) => setCommunity(typeof v === 'string' ? v : null)}
                placeholder={t('Search communities')}
              />
            </div>
          </label>
        )}
        <div className="flex gap-2">
          <Button variant={mode === 'direct' ? 'primary' : 'secondary'} onClick={() => setMode('direct')}>
            {t('Direct assignment')}
          </Button>
          <Button variant={mode === 'invite' ? 'primary' : 'secondary'} onClick={() => setMode('invite')}>
            {t('Invitation')}
          </Button>
        </div>
        <form className="space-y-4" onSubmit={submit}>
          {mode === 'direct' ? (
            <label className="block text-sm font-medium">
              {t('User')}
              <div className="mt-2">
                <SearchableDropdown
                  dropdownKey="users"
                  value={user}
                  onChange={(v) => setUser(typeof v === 'string' ? v : null)}
                  placeholder={t('Search active users')}
                />
              </div>
            </label>
          ) : (
            <label className="block text-sm font-medium">
              {t('Email')}
              <Input name="email" type="email" required className="mt-2" />
            </label>
          )}
          <label className="block text-sm font-medium">
            {t('Scoped role')}
            <div className="mt-2">
              <SearchableDropdown
                dropdownKey="roles"
                value={role}
                onChange={(v) => setRole(typeof v === 'string' ? v : null)}
                placeholder={t('Search active roles')}
              />
            </div>
          </label>
          <Button type="submit" disabled={save.isPending}>
            {t('Save')}
          </Button>
        </form>
        {result && (
          <div className="space-y-2 rounded bg-amber-50 p-3 text-sm">
            <p>
              <strong>{t('Invitation token')}</strong>{' '}
              {t('(shown only now; send it to the invitee, valid until {{date}}):', {
                date: new Date(result.expiresAt).toLocaleDateString(currentLocale()),
              })}
            </p>
            <p className="break-all font-mono">{result.token}</p>
            <Button
              variant="secondary"
              onClick={() =>
                void navigator.clipboard
                  ?.writeText(result.token)
                  .then(() => toast.showSuccess(t('Token copied.')))
                  .catch(() => toast.showError(t('Copy failed. Select the token and copy it manually.')))
              }
            >
              {t('Copy token')}
            </Button>
          </div>
        )}
      </div>
      {org && (
        <div className={`${ui.panel} mt-6 overflow-x-auto`}>
          <table className="w-full text-left text-sm">
            <thead>
              <tr>
                <th className="p-3">{t('User')}</th>
                <th>{t('Role')}</th>
                <th>{t('Status')}</th>
                <th>{t('Change status')}</th>
              </tr>
            </thead>
            <tbody>
              {members.data?.map((m) => (
                <tr className="border-t" key={m.id}>
                  <td className="p-3">{userName(m.userId)}</td>
                  <td>{roleName(m.roleId)}</td>
                  <td>{t(m.status)}</td>
                  <td>
                    <select
                      aria-label={t('Status for {{userName}}', { userName: userName(m.userId) })}
                      value={m.statusId}
                      disabled={changeStatus.isPending}
                      onChange={(e) => changeStatus.mutate({ id: m.id, statusId: e.target.value })}
                    >
                      {statuses.data?.map((s) => (
                        <option key={s.id} value={s.id}>
                          {t(s.name)}
                        </option>
                      ))}
                    </select>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {org && (
        <div className={`${ui.panel} mt-6 overflow-x-auto`}>
          <h2 className="px-4 pt-4 font-semibold">{t('Invitations')}</h2>
          <table className="mt-2 w-full text-left text-sm">
            <thead className="bg-slate-50 text-xs uppercase text-slate-500">
              <tr>
                <th className="px-4 py-3">{t('Email')}</th>
                <th className="px-4 py-3">{t('Role')}</th>
                <th className="px-4 py-3">{t('Status')}</th>
                <th className="px-4 py-3">{t('Expires')}</th>
                <th className="px-4 py-3 text-right">{t('Actions')}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {invitations.data?.map((i) => (
                <tr key={i.id}>
                  <td className="px-4 py-3">{i.email}</td>
                  <td className="px-4 py-3">{roleName(i.roleId)}</td>
                  <td className="px-4 py-3">{t(i.status)}</td>
                  <td className="px-4 py-3 text-slate-500">{new Date(i.expiresAt).toLocaleDateString(currentLocale())}</td>
                  <td className="px-4 py-3">
                    {(i.status === 'Pending' || i.status === 'Expired') && (
                      <div className="flex justify-end gap-2">
                        <Button variant="secondary" disabled={regenerate.isPending} onClick={() => regenerate.mutate(i.id)}>
                          {t('New link')}
                        </Button>
                        <Button variant="danger" disabled={revoke.isPending} onClick={() => void revokeInvitation(i.id, i.email)}>
                          {t('Revoke')}
                        </Button>
                      </div>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {invitations.data?.length === 0 && <p className="p-6 text-center text-sm text-slate-500">{t('No invitations yet.')}</p>}
        </div>
      )}
    </section>
  )
}
