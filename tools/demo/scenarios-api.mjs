// Role-based scenario tests against the seeded demo data. Read-only except where noted (no demo data is deleted).
import fs from 'node:fs'
const G = 'http://localhost:5211'
const ids = JSON.parse(fs.readFileSync(new URL('./demo-ids.json', import.meta.url)))
const O = ids.org, H = ids.communities.heights, GD = ids.communities.gardens
const results = []
let section = ''

async function api(token, method, path, body) {
  const r = await fetch(G + path, {
    method,
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  let json = null
  try { json = JSON.parse(await r.text()) } catch {}
  return { status: r.status, data: json?.data, message: json?.message, errors: json?.errors }
}
async function login(email, password = 'Demo@12345') {
  const r = await api(null, 'POST', '/api/identity/auth/login', { email, password })
  return r.data?.token
}
const q = (o) => '?' + new URLSearchParams(o).toString()
const scope = (c) => q({ organizationId: O, communityId: c })
function check(name, ok, detail = '') {
  results.push({ section, name, ok: !!ok, detail })
  console.log(`${ok ? 'PASS' : 'FAIL'} [${section}] ${name}${detail ? ' — ' + detail : ''}`)
}
const denied = (s) => s === 403 || s === 404

// ------------------------------------------------------------ logins
section = 'Logins'
const accounts = ['manager@demo.local', 'guard.heights@demo.local', 'guard.gardens@demo.local', 'priya.sharma@demo.local', 'neha.sharma@demo.local',
  'arjun.verma@demo.local', 'vikram.singh@demo.local', 'kavya.nair@demo.local', 'sunita.rao@demo.local']
const T = {}
for (const a of accounts) {
  T[a] = await login(a)
  check(`${a} can log in`, !!T[a])
}
T.admin = await login('admin@dwar.local', 'Admin@12345')
check('admin@dwar.local can log in', !!T.admin)
check('wrong password is rejected', (await api(null, 'POST', '/api/identity/auth/login', { email: 'manager@demo.local', password: 'wrong' })).status === 401)
for (const a of accounts) {
  const me = await api(T[a], 'GET', '/api/identity/users/me')
  results.push({ section: 'Permissions', name: a, ok: true, detail: `${me.data.roles.join(', ')}: ${me.data.permissions.length} permissions` })
}

// ------------------------------------------------------------ admin
section = 'Admin'
const dash = await api(T.admin, 'GET', `/api/organization/dashboard/summary${q({ organizationId: O })}`)
check('dashboard summary for Sunrise Residency Group', dash.status === 200 && dash.data?.activeCommunityCount === 2, `communities=${dash.data?.activeCommunityCount}, members=${dash.data?.activeMembershipCount}`)
const inv = await api(T.admin, 'GET', `/api/organization/memberships/organizations/${O}/invitations`)
check('pending invitation for new.owner@demo.local is listed', inv.data?.some((i) => i.email === 'new.owner@demo.local' && i.status === 'Pending'))
const members = await api(T.admin, 'GET', `/api/organization/memberships/organizations/${O}`)
check('organization members listed', members.data?.length >= 10, `${members.data?.length} memberships`)

// ------------------------------------------------------------ manager
section = 'Community Manager'
const m = T['manager@demo.local']
const bH = await api(m, 'GET', `/api/resident/buildings${scope(H)}`)
check('sees Heights buildings (Tower A, Tower B)', bH.data?.items?.length === 2, bH.data?.items?.map((x) => x.name).join(', '))
const bG = await api(m, 'GET', `/api/resident/buildings${scope(GD)}`)
check('sees Gardens buildings (Villa Block)', bG.data?.items?.length === 1, bG.data?.items?.map((x) => x.name).join(', '))
const uH = await api(m, 'GET', `/api/resident/units${scope(H)}`)
check('sees 7 Heights units', uH.data?.totalCount === 7, uH.data?.items?.map((x) => x.unitNumber).join(', '))
const rH = await api(m, 'GET', `/api/resident/residents${scope(H)}&pageSize=50`)
check('sees 6 Heights residents with contact details', rH.data?.totalCount === 6 && rH.data.items.some((x) => x.email), rH.data?.items?.map((x) => `${x.firstName} ${x.lastName} (${x.approvalStatus})`).join(', '))
const rep = await api(m, 'GET', `/api/resident/reports/community-summary${scope(H)}`)
check('Heights report', rep.status === 200, JSON.stringify(rep.data))
const act = await api(m, 'GET', `/api/resident/audit-events${scope(H)}&pageSize=100`)
check('activity log has resident events', act.data?.totalCount > 0, `${act.data?.totalCount} events; actions: ${[...new Set(act.data?.items?.map((e) => e.action))].join(', ')}`)
const vikram = rH.data.items.find((x) => x.firstName === 'Vikram')
const noReason = await api(m, 'POST', `/api/resident/residents/${vikram.id}/reject${scope(H)}`, {})
check('reject without a reason is refused (Vikram stays PENDING)', noReason.status >= 400, `${noReason.status} ${noReason.message ?? ''}`)
check('cannot create an organization', denied((await api(m, 'POST', '/api/organization/organizations', { code: 'X-NOPE', name: 'nope' })).status))
check('cannot create users', denied((await api(m, 'POST', '/api/identity/users', { email: 'x@demo.local', password: 'Demo@12345', roleIds: [] })).status))
check('cannot manage departments', denied((await api(m, 'GET', '/api/masterdata/departments')).status))

// ------------------------------------------------------------ guards
section = 'Security Guard (Heights)'
const g = T['guard.heights@demo.local']
const gr = await api(g, 'GET', `/api/resident/residents${scope(H)}&pageSize=50`)
check('can view Heights residents', gr.status === 200 && gr.data?.totalCount === 6, `${gr.data?.totalCount} residents`)
check('resident contact details are hidden', gr.data?.items?.every((x) => !x.email && !x.phone), gr.data?.items?.map((x) => x.email ?? 'hidden').join(', '))
check('can view buildings and units', (await api(g, 'GET', `/api/resident/buildings${scope(H)}`)).status === 200 && (await api(g, 'GET', `/api/resident/units${scope(H)}`)).data?.totalCount === 7)
check('cannot see Gardens residents', ((r) => denied(r.status) || r.data?.totalCount === 0)(await api(g, 'GET', `/api/resident/residents${scope(GD)}`)))
check('cannot create a building', denied((await api(g, 'POST', '/api/resident/buildings', { organizationId: O, communityId: H, code: 'X', name: 'X' })).status))
check('cannot approve residents', denied((await api(g, 'POST', `/api/resident/residents/${vikram.id}/approve${scope(H)}`, {})).status))
check('cannot view reports', denied((await api(g, 'GET', `/api/resident/reports/community-summary${scope(H)}`)).status))
check('cannot register residents', denied((await api(g, 'POST', '/api/resident/residents', { organizationId: O, communityId: H, firstName: 'X', lastName: 'Y', residentTypeId: '51000000-0000-0000-0000-000000000031' })).status))

section = 'Security Guard (Gardens)'
const g2 = T['guard.gardens@demo.local']
const g2r = await api(g2, 'GET', `/api/resident/residents${scope(GD)}`)
check('sees only Gardens residents (Sunita Rao)', g2r.data?.totalCount === 1, g2r.data?.items?.map((x) => x.firstName + ' ' + x.lastName).join(', '))
check('cannot see Heights residents', ((r) => denied(r.status) || r.data?.totalCount === 0)(await api(g2, 'GET', `/api/resident/residents${scope(H)}`)))

// ------------------------------------------------------------ residents (mobile app API)
section = 'Residents (app)'
const expect = {
  'priya.sharma@demo.local': ['APPROVED', ['A-101']],
  'neha.sharma@demo.local': ['APPROVED', ['A-101']],
  'arjun.verma@demo.local': ['APPROVED', ['A-102']],
  'vikram.singh@demo.local': ['PENDING', []],
  'kavya.nair@demo.local': ['REJECTED', []],
  'sunita.rao@demo.local': ['APPROVED', ['V-01']],
}
for (const [email, [status, units]] of Object.entries(expect)) {
  const ov = await api(T[email], 'GET', '/api/resident/me/overview')
  const s = ov.data?.communityScopes?.[0]
  const got = ov.data?.unitAssignments?.map((u) => u.unitNumber) ?? []
  check(`${email}: ${status}, flats [${units}]`, s?.approvalStatusCode === status && JSON.stringify(got) === JSON.stringify(units),
    `${s?.communityName}: ${s?.approvalStatusCode}${s?.rejectionReason ? ` ("${s.rejectionReason}")` : ''}; flats ${got.map((u, i) => `${u}/${ov.data.unitAssignments[i].buildingName ?? 'standalone'}`).join(', ') || 'none'}; actions [${s?.allowedActions}]`)
}
const kav = await api(T['kavya.nair@demo.local'], 'GET', '/api/resident/me/overview')
check('rejected resident is offered RESUBMIT', kav.data?.communityScopes?.[0]?.allowedActions?.includes('RESUBMIT') || kav.data?.communityScopes?.[0]?.allowedActions?.some((a) => /resubmit/i.test(a)), `${kav.data?.communityScopes?.[0]?.allowedActions}`)
const p = T['priya.sharma@demo.local']
check('resident cannot list all residents', denied((await api(p, 'GET', `/api/resident/residents${scope(H)}`)).status))
check('resident cannot list buildings', denied((await api(p, 'GET', `/api/resident/buildings${scope(H)}`)).status))
check('resident cannot approve anyone', denied((await api(p, 'POST', `/api/resident/residents/${vikram.id}/approve${scope(H)}`, {})).status))
check('resident cannot register in Gardens (no membership)', (await api(p, 'POST', '/api/resident/me/community-registrations', { organizationId: O, communityId: GD, firstName: 'P', lastName: 'S', residentTypeId: '51000000-0000-0000-0000-000000000031' })).status >= 400)
const avail = await api(T['sunita.rao@demo.local'], 'GET', '/api/resident/me/available-communities')
check('available communities for registration', avail.status === 200, (avail.data?.items ?? avail.data ?? []).map((c) => c.communityName).join(', ') || 'none')

fs.writeFileSync(new URL('./scenarios-api.json', import.meta.url), JSON.stringify(results, null, 2))
const fails = results.filter((r) => !r.ok)
console.log(`\n${results.length - fails.length}/${results.length} passed`)
