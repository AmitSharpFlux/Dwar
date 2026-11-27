import { useEffect } from 'react'
import { Link } from 'react-router-dom'
import { toastBus } from '../../../components/common/Toast/toastBus'
import { ui } from '../../../design-system/tokens'
import { t } from '../../../i18n'

export default function ForbiddenPage() {
  useEffect(() => toastBus.error(t('You do not have permission to open that page.')), [])
  return (
    <section className={`${ui.panel} mx-auto max-w-xl p-8 text-center`}>
      <p className="text-sm font-semibold uppercase tracking-wide text-rose-600">{t('403 Forbidden')}</p>
      <h1 className="mt-2 text-2xl font-bold">{t('You do not have permission to view this page.')}</h1>
      <p className="mt-2 text-sm text-slate-500">{t('Ask an administrator to grant the required permission.')}</p>
      <Link className={`${ui.secondaryButton} mt-6 inline-flex`} to="/">
        {t('Return to an available page')}
      </Link>
    </section>
  )
}
