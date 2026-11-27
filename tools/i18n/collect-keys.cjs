const fs = require('fs')
const path = require('path')
const ROOT = 'D:/Amit/Dwar/'
function walk(d, o = []) {
  for (const e of fs.readdirSync(d, { withFileTypes: true })) {
    const p = path.join(d, e.name)
    if (e.isDirectory()) { if (!['node_modules', 'bin', 'obj', 'Migrations', 'i18n'].includes(e.name)) walk(p, o) }
    else o.push(p)
  }
  return o
}
const keys = new Set()
const unq = (s) => s.replace(/\\'/g, "'").replace(/\\\\/g, '\\')
for (const f of walk(ROOT + 'Dwar_frontend/src').filter((f) => /\.tsx?$/.test(f) && !/\.test\./.test(f))) {
  const s = fs.readFileSync(f, 'utf8')
  for (const m of s.matchAll(/\b(?:t|tr)\('((?:[^'\\]|\\.)*)'/g)) keys.add(unq(m[1]))
  for (const m of s.matchAll(/\b(?:label|title|message|confirmLabel|successMessage):\s*'([^']*[A-Za-z][^']*)'/g)) keys.add(m[1])
  for (const m of s.matchAll(/(?:showSuccess|showError|showInfo|\.success|\.error|\.info)\(\s*(?:[^'()]*\?\s*)?'([^']+)'(?:\s*:\s*'([^']+)')?/g)) {
    keys.add(m[1]); if (m[2]) keys.add(m[2])
  }
  for (const m of s.matchAll(/return '([^']*[A-Za-z][^']*\.)'/g)) keys.add(m[1])
  for (const m of s.matchAll(/^\s{2,}(?:\w+|'[^']+'):\s*'([A-Z][^']+\.)',?$/gm)) keys.add(m[1])
}
;['Units', 'Occupied', 'Vacant', 'Active residents', 'Pending approvals', 'Owners', 'Tenants'].forEach((k) => keys.add(k))
;[
  'APPROVED', 'PENDING', 'REJECTED', 'INACTIVE', 'Active', 'Pending', 'Revoked', 'Suspended', 'Accepted', 'Expired',
  'Owner', 'Tenant', 'Family Member', 'Other', 'Apartment', 'Villa', 'Independent House', 'Occupied', 'Vacant', 'Under Maintenance', 'Spouse', 'Child', 'Parent',
  'Resident registration submitted', 'Resident registration approved', 'Resident registration rejected', 'Resident registration pending',
  'Resident registration inactive', 'Resident unit assigned', 'Resident unit removed', 'Resident updated',
  'Administration', 'Saved successfully.', 'Membership assigned.', 'Invitation created.', 'Resident approved.', 'Resident rejected.',
  'Registration resubmitted.', 'Resident deactivated.', 'Resident reactivated.', 'Resident updated.',
  'Select Unit type and Occupancy status.', 'Select Unit type.', 'Select Occupancy status.', 'Language', 'My profile',
].forEach((k) => keys.add(k))
const back = new Set()
for (const f of walk(ROOT + 'Dwar_backend/src').filter((f) => f.endsWith('.cs'))) {
  const s = fs.readFileSync(f, 'utf8')
  for (const m of s.matchAll(/(?:Fail|Ok)\([^"]*?"([^"{}]*[A-Za-z][^"{}]*)"/g)) back.add(m[1])
}
;[
  'Validation failed.', 'An unexpected error occurred.', 'Authentication is required.', 'Access is forbidden.', 'Invalid email or password.', 'Request failed.',
  'The field SortOrder must be between 0 and 100000.', "The field Password must be a string or array type with a minimum length of '8'.",
].forEach((k) => back.add(k))
for (const k of back) keys.add(k)
const list = [...keys].filter((k) => k && /[A-Za-z]/.test(k)).sort()
fs.writeFileSync(path.join(__dirname, 'all-keys.json'), JSON.stringify(list, null, 1))
console.log(list.length, 'keys;', back.size, 'backend')
console.log(list.join('\n'))
