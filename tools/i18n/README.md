# Translations (English / मराठी / हिंदी)

The web app uses i18next with the **English text as the key** (`Dwar_frontend/src/i18n`).
English needs no dictionary; Marathi and Hindi live in `src/i18n/locales/mr.ts` and `hi.ts`.

When you add UI text, write it as `t('English text')` (import `t` from `src/i18n`), with
`{{placeholders}}` for values: `t('Deactivate {{name}}?', { name })`. Then add the same key to `mr.ts` and `hi.ts`.

Check that every key used by the app (and every message returned by the APIs) has a translation:

    node coverage.cjs

It prints missing keys and placeholder mismatches per language.
