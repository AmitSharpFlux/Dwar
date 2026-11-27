import { useAuthStore } from '../../auth/store/authStore'
import { LanguageSwitcher } from '../../../components/common/LanguageSwitcher/LanguageSwitcher'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

export default function ProfilePage() {
  const user = useAuthStore((state) => state.currentUser)
  return (
    <section className="max-w-3xl">
      <h1 className="text-2xl font-bold">{t('My profile')}</h1>
      <p className="mt-1 text-sm text-slate-600">{t('Your account details and preferences.')}</p>
      <div className={`${ui.panel} mt-6 divide-y divide-slate-100`}>
        <div className="flex items-center gap-4 p-6">
          <div className="grid h-14 w-14 place-items-center rounded-full bg-indigo-100 text-xl font-bold text-indigo-700">
            {user?.email?.charAt(0).toUpperCase() ?? 'A'}
          </div>
          <div>
            <p className="font-semibold">{user?.email}</p>
            <p className="text-sm text-slate-600">{user?.roles.length ? user.roles.join(', ') : t('No roles')}</p>
          </div>
        </div>
        <div className="flex flex-wrap items-center justify-between gap-4 p-6">
          <div>
            <p className="font-medium">{t('Language')}</p>
            <p className="text-sm text-slate-600">{t('Choose the language for menus, pages and messages.')}</p>
          </div>
          <LanguageSwitcher />
        </div>
        <div className="p-6">
          <p className="font-medium">{t('Permissions')}</p>
          <p className="mt-1 text-sm text-slate-600">
            {t('{{count}} permissions granted through your roles.', { count: user?.permissions.length ?? 0 })}
          </p>
        </div>
      </div>
    </section>
  )
}
