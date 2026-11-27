import { useTranslation } from 'react-i18next'
import { languages, setLanguage, t, type LanguageCode } from '../../../i18n'
import { toastBus } from '../Toast/toastBus'

/** Language picker (English / मराठी / हिंदी). The choice is saved in this browser and applied immediately. */
export function LanguageSwitcher({ className = '' }: { className?: string }) {
  const { i18n } = useTranslation()
  return (
    <label className={`flex items-center gap-2 text-sm text-slate-600 ${className}`}>
      <span aria-hidden="true">🌐</span>
      <span className="sr-only">{t('Language')}</span>
      <select
        aria-label={t('Language')}
        className="h-10 min-w-32"
        value={i18n.language}
        onChange={(event) => {
          setLanguage(event.target.value as LanguageCode)
          toastBus.success(
            t('Language changed to {{language}}.', { language: languages.find((l) => l.code === event.target.value)?.label }),
          )
        }}
      >
        {languages.map((language) => (
          <option key={language.code} value={language.code}>
            {language.label}
          </option>
        ))}
      </select>
    </label>
  )
}
