import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuthStore } from '../../auth/store/authStore'
import { filesApi } from '../../../api/files'
import { getApiErrorMessage } from '../../../api/apiClient'
import { PhotoField } from '../../../components/common/Files/PhotoField'
import { useToast } from '../../../components/common/Toast/useToast'
import { LanguageSwitcher } from '../../../components/common/LanguageSwitcher/LanguageSwitcher'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

export default function ProfilePage() {
  const user = useAuthStore((state) => state.currentUser)
  const queryClient = useQueryClient()
  const { showError, showSuccess } = useToast()
  const photo = useQuery({ queryKey: ['my-photo'], queryFn: filesApi.myPhoto, meta: { silent: true } })

  async function changePhoto(fileId: string | null) {
    try {
      const result = fileId ? await filesApi.setMyPhoto(fileId) : await filesApi.removeMyPhoto()
      queryClient.setQueryData(['my-photo'], result)
      showSuccess(t(fileId ? 'Profile photo updated.' : 'Profile photo removed.'))
    } catch (error) {
      showError(t(getApiErrorMessage(error)))
    }
  }
  return (
    <section className="max-w-3xl">
      <h1 className="text-2xl font-bold">{t('My profile')}</h1>
      <p className="mt-1 text-sm text-slate-600">{t('Your account details and preferences.')}</p>
      <div className={`${ui.panel} mt-6 divide-y divide-slate-100`}>
        <div className="flex flex-wrap items-center gap-6 p-6">
          {photo.isSuccess ? (
            <PhotoField
              purpose="PROFILE_PHOTO"
              currentUrl={photo.data.photoUrl}
              name={user?.email}
              onChange={(id) => void changePhoto(id)}
            />
          ) : (
            <div className="grid h-20 w-20 place-items-center rounded-full bg-indigo-100 text-2xl font-bold text-indigo-700">
              {user?.email?.charAt(0).toUpperCase() ?? 'A'}
            </div>
          )}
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
