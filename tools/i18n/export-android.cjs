#!/usr/bin/env node
// Builds the Android app's translation files (Dwar_android/app/src/main/assets/i18n/{mr,hi}.json).
// Sources: the web admin dictionaries (so server messages are translated the same way on both)
// plus the Resident API notification texts and Dwar_android/i18n/mobile-strings.json (mobile-only text; it wins on conflicts).
// Then checks every tr("...") key used in the Android code and lists any that have no translation.
// Usage (from the repo root): node tools/i18n/export-android.cjs   (exit code 1 if a key is missing)
const fs = require('fs')
const path = require('path')

const root = path.resolve(__dirname, '..', '..')
const webLocales = path.join(root, 'Dwar_frontend', 'src', 'i18n', 'locales')
const android = path.join(root, 'Dwar_android')
const outDir = path.join(android, 'app', 'src', 'main', 'assets', 'i18n')
const languages = ['mr', 'hi']

function loadWeb(lang) {
  const src = fs.readFileSync(path.join(webLocales, `${lang}.ts`), 'utf8')
  const body = src.slice(src.indexOf('= {') + 2, src.lastIndexOf('}') + 1)
  return Function(`return (${body})`)()
}

// Notification texts shared with the Resident API (pushes and the in-app list use the same wording).
const serverTexts = JSON.parse(fs.readFileSync(path.join(root, 'Dwar_backend', 'src', 'Dwar.Resident.Api', 'Localization', 'notification-texts.json'), 'utf8'))
delete serverTexts._comment
const mobile = JSON.parse(fs.readFileSync(path.join(android, 'i18n', 'mobile-strings.json'), 'utf8'))
delete mobile._comment

function kotlinFiles(dir) {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap((e) => {
    const full = path.join(dir, e.name)
    if (e.isDirectory()) return kotlinFiles(full)
    return e.name.endsWith('.kt') ? [full] : []
  })
}
const usedKeys = new Set()
for (const file of kotlinFiles(path.join(android, 'app', 'src', 'main', 'java'))) {
  const text = fs.readFileSync(file, 'utf8')
  for (const m of text.matchAll(/\btr\(\s*"((?:[^"\\]|\\.)*)"/g)) usedKeys.add(m[1].replace(/\\(.)/g, '$1'))
}

fs.mkdirSync(outDir, { recursive: true })
let missing = 0
for (const lang of languages) {
  const dict = { ...loadWeb(lang) }
  for (const [key, value] of Object.entries(serverTexts)) if (value[lang]) dict[key] = value[lang]
  for (const [key, value] of Object.entries(mobile)) {
    if (!value[lang]) throw new Error(`mobile-strings.json: "${key}" has no "${lang}" translation`)
    dict[key] = value[lang]
  }
  const sorted = Object.fromEntries(Object.keys(dict).sort().map((k) => [k, dict[k]]))
  fs.writeFileSync(path.join(outDir, `${lang}.json`), JSON.stringify(sorted, null, 1) + '\n')
  const absent = [...usedKeys].filter((k) => !(k in dict))
  missing += absent.length
  absent.forEach((k) => console.log(`MISSING ${lang}: ${k}`))
  console.log(`${lang}.json: ${Object.keys(sorted).length} entries; app uses ${usedKeys.size} keys, ${absent.length} missing`)
}
process.exit(missing ? 1 : 0)
