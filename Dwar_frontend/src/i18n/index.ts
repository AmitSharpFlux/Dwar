import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import mr from './locales/mr'
import hi from './locales/hi'

/**
 * Translations use the English text itself as the key (keySeparator/nsSeparator disabled), so:
 *  - English needs no dictionary: a missing key falls back to the key text;
 *  - any English message (including messages returned by the APIs) is translated if the dictionary has it.
 * Interpolation uses {{name}} placeholders: t('Deactivate {{name}}?', { name }).
 */
export const languages = [
  { code: 'en', label: 'English', locale: 'en-IN' },
  { code: 'mr', label: 'मराठी', locale: 'mr-IN' },
  { code: 'hi', label: 'हिंदी', locale: 'hi-IN' },
] as const
export type LanguageCode = (typeof languages)[number]['code']

const STORAGE_KEY = 'dwar.language'

function storedLanguage(): LanguageCode {
  try {
    const value = localStorage.getItem(STORAGE_KEY)
    return languages.some((l) => l.code === value) ? (value as LanguageCode) : 'en'
  } catch {
    return 'en'
  }
}

void i18n.use(initReactI18next).init({
  resources: { en: { translation: {} }, mr: { translation: mr }, hi: { translation: hi } },
  lng: storedLanguage(),
  fallbackLng: 'en',
  keySeparator: false,
  nsSeparator: false,
  interpolation: { escapeValue: false },
  returnEmptyString: false,
})

function applyDocumentLanguage(code: string) {
  if (typeof document !== 'undefined') document.documentElement.lang = code
}
applyDocumentLanguage(i18n.language)

export function setLanguage(code: LanguageCode) {
  try {
    localStorage.setItem(STORAGE_KEY, code)
  } catch {
    /* preference not persisted */
  }
  applyDocumentLanguage(code)
  void i18n.changeLanguage(code)
}

/** Translate outside or inside components. Components re-render on language change (see App). */
export function t(key: string, options?: Record<string, unknown>): string {
  return (options ? i18n.t(key, options) : i18n.t(key)) as string
}

/** Locale for dates and numbers in the current language. */
export function currentLocale(): string {
  return languages.find((l) => l.code === i18n.language)?.locale ?? 'en-IN'
}

export default i18n
