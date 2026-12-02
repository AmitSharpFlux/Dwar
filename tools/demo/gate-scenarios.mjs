// Gate & visitor scenarios through the real gateway, as the real users (guard, residents, manager).
// Records are kept as demo data. Usage: node tools/demo/gate-scenarios.mjs   (exit code 1 if any check fails)
const G = 'http://localhost:5211'
const PASSWORD = 'Demo@12345'
let pass = 0, fail = 0
const check = (name, ok, detail = '') => { ok ? pass++ : fail++; console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ' — ' + detail : ''}`) }

async function api(token, method, path, body) {
  const r = await fetch(G + path, {
    method,
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  const text = await r.text()
  let json = null
  try { json = JSON.parse(text) } catch {}
  return { status: r.status, data: json?.data, message: json?.message, errors: json?.errors }
}
const login = async (email, password = PASSWORD) => (await api(null, 'POST', '/api/identity/auth/login', { email, password })).data.token
const q = (o) => '?' + new URLSearchParams(Object.entries(o).filter(([, v]) => v !== undefined && v !== null)).toString()

const guard = await login('guard.heights@demo.local')
const priya = await login('priya.sharma@demo.local')
const neha = await login('neha.sharma@demo.local')
const arjun = await login('arjun.verma@demo.local')
const manager = await login('manager@demo.local')
const guardGardens = await login('guard.gardens@demo.local')

// --- guard setup
const communities = await api(guard, 'GET', '/api/resident/gate/my-communities')
check('guard sees only the community they guard', communities.status === 200 && communities.data.length === 1 && communities.data[0].communityName === 'Sunrise Heights', communities.data?.map((c) => c.communityName).join(', '))
const S = { organizationId: communities.data[0].organizationId, communityId: communities.data[0].communityId }
const units = await api(guard, 'GET', '/api/resident/gate/units' + q({ ...S, search: 'A-101' }))
const a101 = units.data.items.find((u) => u.unitNumber === 'A-101')
check('guard finds flat A-101 and how many residents use the app', !!a101 && a101.appResidents >= 2, a101 ? `${a101.label}, ${a101.appResidents} app residents` : '')
const myUnits = await api(priya, 'GET', '/api/resident/me/gate/units')
check('resident sees their own flat', myUnits.data?.some((u) => u.unitId === a101.unitId))

// --- 1. walk-in guest -> approve -> in -> out
const unread0 = (await api(priya, 'GET', '/api/resident/me/notifications/unread-count')).data.count
const walk = await api(guard, 'POST', '/api/resident/gate/visits', { ...S, unitId: a101.unitId, visitorType: 'GUEST', visitorName: 'Rohan Mehta', visitorPhone: '+919811112222', vehicleNumber: 'MH 12 XY 4321' })
check('guard logs a walk-in guest', walk.status === 201 && walk.data.status === 'PENDING_APPROVAL', walk.message)
const unread1 = (await api(priya, 'GET', '/api/resident/me/notifications/unread-count')).data.count
check('resident gets an in-app notification', unread1 === unread0 + 1, `${unread0} -> ${unread1}`)
const pending = await api(priya, 'GET', '/api/resident/me/gate/visits' + q({ pendingOnly: true }))
check('resident sees the request', pending.data.items.some((v) => v.id === walk.data.id))
check('arjun (other flat) cannot approve it', (await api(arjun, 'POST', `/api/resident/me/gate/visits/${walk.data.id}/approve`)).status === 404)
check('guard cannot let them in before approval', (await api(guard, 'POST', `/api/resident/gate/visits/${walk.data.id}/check-in`, S)).status === 409)
const approve = await api(priya, 'POST', `/api/resident/me/gate/visits/${walk.data.id}/approve`)
check('priya approves', approve.status === 200 && approve.data.status === 'APPROVED', approve.message)
check('neha cannot decide again', (await api(neha, 'POST', `/api/resident/me/gate/visits/${walk.data.id}/deny`, {})).status === 409)
const active = await api(guard, 'GET', '/api/resident/gate/visits/active' + q(S))
check('guard sees the approval on the active list', active.data.find((v) => v.id === walk.data.id)?.status === 'APPROVED')
check('guard checks the guest in', (await api(guard, 'POST', `/api/resident/gate/visits/${walk.data.id}/check-in`, S)).data?.status === 'CHECKED_IN')
check('guard checks the guest out', (await api(guard, 'POST', `/api/resident/gate/visits/${walk.data.id}/check-out`, S)).data?.status === 'CHECKED_OUT')

// --- 2. denied delivery
const deny = await api(guard, 'POST', '/api/resident/gate/visits', { ...S, unitId: a101.unitId, visitorType: 'DELIVERY', visitorName: 'Delivery agent', company: 'QuickMart' })
const denied = await api(neha, 'POST', `/api/resident/me/gate/visits/${deny.data.id}/deny`, { reason: 'Did not order anything' })
check('neha denies an unexpected delivery', denied.data?.status === 'DENIED', denied.message)

// --- 3. parcel left at gate
const parcel = await api(guard, 'POST', '/api/resident/gate/visits', { ...S, unitId: a101.unitId, visitorType: 'DELIVERY', visitorName: 'Courier', company: 'Swift Parcels', leaveAtGate: true })
check('guard leaves a parcel at the gate (code hidden from guard)', parcel.data?.status === 'AT_GATE' && parcel.data.collectionCode === null)
const mine = (await api(priya, 'GET', '/api/resident/me/gate/visits' + q({ pendingOnly: true }))).data.items.find((v) => v.id === parcel.data.id)
check('resident gets the 6-digit collection code', /^[0-9]{6}$/.test(mine?.collectionCode ?? ''), mine?.collectionCode)
const parcelMatch = await api(guard, 'POST', '/api/resident/gate/verify-code', { ...S, code: mine.collectionCode })
check('code at the gate is recognised as a parcel', parcelMatch.data?.kind === 'PARCEL')
check('wrong code is refused', (await api(guard, 'POST', `/api/resident/gate/visits/${parcel.data.id}/collect`, { ...S, code: mine.collectionCode === '000000' ? '111111' : '000000' })).status === 400)
check('right code hands the parcel over', (await api(guard, 'POST', `/api/resident/gate/visits/${parcel.data.id}/collect`, { ...S, code: mine.collectionCode })).data?.status === 'COLLECTED')

// --- 4. pre-approved guest
const now = Date.now()
const passReq = { unitId: a101.unitId, visitorType: 'GUEST', visitorName: 'Anita (sister)', visitorPhone: '+919822223333', validFrom: new Date(now - 60e3).toISOString(), validUntil: new Date(now + 6 * 3600e3).toISOString(), maxEntries: 2 }
const created = await api(priya, 'POST', '/api/resident/me/gate/passes', passReq)
check('resident pre-approves a guest and gets a code', created.status === 201 && /^[0-9]{6}$/.test(created.data.code), created.data?.code)
const passMatch = await api(guard, 'POST', '/api/resident/gate/verify-code', { ...S, code: created.data.code })
check('guard verifies the code', passMatch.data?.kind === 'PASS' && passMatch.data.pass.visitorName === 'Anita (sister)')
const passIn = await api(guard, 'POST', `/api/resident/gate/passes/${created.data.id}/check-in`, { ...S, guestCount: 2 })
check('pre-approved guest walks in without a call', passIn.data?.status === 'CHECKED_IN' && passIn.data.source === 'PRE_APPROVED')
check('another community’s guard cannot use the code', (await api(guardGardens, 'POST', '/api/resident/gate/verify-code', { ...S, code: created.data.code })).status === 404)
const bad = await api(priya, 'POST', '/api/resident/me/gate/passes', { ...passReq, validUntil: passReq.validFrom })
check('invalid pass dates are refused', bad.status === 400, bad.message)
const cab = await api(priya, 'POST', '/api/resident/me/gate/passes', { ...passReq, visitorType: 'CAB', visitorName: 'Airport cab', company: 'CityCabs', maxEntries: 1 })
check('resident cancels a pass', (await api(priya, 'POST', `/api/resident/me/gate/passes/${cab.data.id}/cancel`)).data?.status === 'CANCELLED')
check('cancelled code no longer works', (await api(guard, 'POST', '/api/resident/gate/verify-code', { ...S, code: cab.data.code })).status === 404)

// --- 5. daily help (reuse if the demo maid already exists)
let helpers = (await api(priya, 'GET', '/api/resident/me/gate/daily-help')).data
let maid = helpers.find((h) => h.phone === '+919800011111')
if (!maid) maid = (await api(priya, 'POST', '/api/resident/me/gate/daily-help', { unitId: a101.unitId, name: 'Lakshmi', phone: '+919800011111', category: 'MAID' })).data
check('resident registers daily help with a passcode', /^[0-9]{6}$/.test(maid?.passcode ?? ''), maid?.passcode)
const helpMatch = await api(guard, 'POST', '/api/resident/gate/verify-code', { ...S, code: maid.passcode })
check('guard recognises the passcode', helpMatch.data?.kind === 'DAILY_HELP')
if (helpMatch.data?.dailyHelp?.isInside) await api(guard, 'POST', `/api/resident/gate/daily-help/${maid.id}/attendance`, S)
const helpIn = await api(guard, 'POST', `/api/resident/gate/daily-help/${maid.id}/attendance`, S)
check('daily help checked in', helpIn.data?.action === 'entered', helpIn.message)
check('shows as inside at the gate', (await api(guard, 'GET', '/api/resident/gate/daily-help/inside' + q(S))).data.some((h) => h.id === maid.id))
const helpOut = await api(guard, 'POST', `/api/resident/gate/daily-help/${maid.id}/attendance`, S)
check('daily help checked out', helpOut.data?.action === 'left')
const attendance = await api(priya, 'GET', `/api/resident/me/gate/daily-help/${maid.id}/attendance`)
check('resident sees attendance history', attendance.data?.items.length >= 1)

// --- 6. vehicles
let cars = (await api(priya, 'GET', '/api/resident/me/gate/vehicles')).data
if (!cars.some((v) => v.registrationNumber === 'MH12DE1433')) await api(priya, 'POST', '/api/resident/me/gate/vehicles', { unitId: a101.unitId, registrationNumber: 'MH 12 DE 1433', vehicleType: 'CAR', description: 'White hatchback' })
const lookup = await api(guard, 'GET', '/api/resident/gate/vehicles' + q({ ...S, number: 'de1433' }))
check('guard finds the flat from a number plate', lookup.data?.items[0]?.unitLabel?.endsWith('A-101'), lookup.data?.items[0]?.unitLabel)

// --- 7. SOS
const sos = await api(neha, 'POST', '/api/resident/me/gate/alerts', { alertType: 'MEDICAL', message: 'Need help with an elderly parent' })
check('resident raises an emergency alert', sos.status === 201, sos.message)
const openAlerts = await api(guard, 'GET', '/api/resident/gate/alerts' + q(S))
check('guard sees the open alert', openAlerts.data?.items.some((a) => a.id === sos.data.id))
check('guard acknowledges', (await api(guard, 'POST', `/api/resident/gate/alerts/${sos.data.id}/acknowledge`, S)).data?.status === 'ACKNOWLEDGED')
check('guard resolves', (await api(guard, 'POST', `/api/resident/gate/alerts/${sos.data.id}/resolve`, S)).data?.status === 'RESOLVED')
const nehaNotes = (await api(neha, 'GET', '/api/resident/me/notifications' + q({ pageSize: 10 }))).data.items.map((n) => n.eventCode)
check('resident is told security responded', nehaNotes.includes('GATE_ALERT_ACKNOWLEDGED') && nehaNotes.includes('GATE_ALERT_RESOLVED'))

// --- 8. manager records and permissions
const log = await api(manager, 'GET', '/api/resident/gate/visits' + q({ ...S, pageSize: 50 }))
check('manager sees the visitor log', log.status === 200 && log.data.totalCount >= 4, `${log.data?.totalCount} visits`)
check('resident cannot read the visitor log', (await api(priya, 'GET', '/api/resident/gate/visits' + q(S))).status === 403)
check('guard cannot read the full visitor log', (await api(guard, 'GET', '/api/resident/gate/visits' + q(S))).status === 403)
check('resident cannot work the gate', (await api(priya, 'POST', '/api/resident/gate/visits', { ...S, unitId: a101.unitId, visitorType: 'GUEST', visitorName: 'x' })).status === 403)
const registry = await api(manager, 'GET', '/api/resident/gate/daily-help' + q(S))
check('manager sees the daily help registry', registry.data?.items.some((h) => h.id === maid.id))
const read = await api(priya, 'POST', '/api/resident/me/notifications/read-all')
check('resident marks notifications read', read.status === 200 && (await api(priya, 'GET', '/api/resident/me/notifications/unread-count')).data.count === 0)

// --- 9. leave one request waiting so the phone/web show it
const waiting = await api(guard, 'POST', '/api/resident/gate/visits', { ...S, unitId: a101.unitId, visitorType: 'SERVICE', visitorName: 'Electrician', company: 'PowerFix' })
check('a pending request is left for Priya to answer in the app', waiting.data?.status === 'PENDING_APPROVAL')

console.log(`\n${pass}/${pass + fail} passed`)
process.exit(fail ? 1 : 0)
