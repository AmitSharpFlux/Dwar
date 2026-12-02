// Reports translation keys used by the app that are missing from mr/hi, and placeholder mismatches.
const fs = require('fs')
const path = require('path')
require('child_process').execSync('node collect-keys.cjs', { cwd: __dirname, stdio: 'ignore' })
const keys = JSON.parse(fs.readFileSync(path.join(__dirname, 'all-keys.json'), 'utf8'))
const ignore = new Set(['USERS_CREATE', 'USERS_VIEW', 'sub', 'units', 'departments', 'actions', 'available-communities', 'community-registrations',
  'registration-status', 'resident-profile', '[API ERROR] ', 'Healthy',
  // gate route segments and test fixture text picked up from backend sources
  'alerts', 'daily-help', 'passes', 'read-all', 'unread-count', 'vehicles', 'visits', 'Tower A · A-101'])
function load(file) {
  const src = fs.readFileSync(file, 'utf8').replace(/^\/\*.*\*\/\n/, '').replace(/^\/\/.*\n/gm, '')
  const body = src.slice(src.indexOf('{'), src.lastIndexOf('}') + 1)
  return Function('"use strict";return (' + body + ')')()
}
const root = 'D:/Amit/Dwar/Dwar_frontend/src/i18n/locales/'
for (const lang of ['mr', 'hi']) {
  const dict = load(root + lang + '.ts')
  const missing = keys.filter((k) => !ignore.has(k) && !(k in dict))
  const ph = (s) => [...s.matchAll(/\{\{(\w+)\}\}/g)].map((m) => m[1]).sort().join(',')
  const bad = Object.entries(dict).filter(([k, v]) => ph(k) !== ph(v))
  console.log(`${lang}: ${Object.keys(dict).length} entries, ${missing.length} missing, ${bad.length} placeholder mismatches`)
  missing.forEach((k) => console.log('   missing:', JSON.stringify(k)))
  bad.forEach(([k]) => console.log('   placeholder:', JSON.stringify(k)))
}
