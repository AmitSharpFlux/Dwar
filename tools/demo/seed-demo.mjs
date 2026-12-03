// Seeds a persistent demo society through the real APIs (via the gateway). Safe to re-run: existing records are reused.
// Every step runs as the user who would do it in real life (admin, manager, resident).
import fs from 'node:fs'

const G = 'http://localhost:5211'
const PASSWORD = 'Demo@12345'
const ADMIN = { email: 'admin@dwar.local', password: 'Admin@12345' }
const ACTIVE_STATUS = '40000000-0000-0000-0000-000000000002'
const log = (...a) => console.log(...a)
const out = { users: {}, roles: {}, org: null, communities: {}, buildings: {}, units: {}, residents: {}, departments: [] }

async function api(token, method, path, body, { allow = [] } = {}) {
  const r = await fetch(G + path, {
    method,
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  const text = await r.text()
  let json = null
  try { json = JSON.parse(text) } catch {}
  if (!r.ok && !allow.includes(r.status)) throw new Error(`${method} ${path} -> ${r.status} ${json?.message ?? ''} ${JSON.stringify(json?.errors ?? text.slice(0, 200))}`)
  return { status: r.status, data: json?.data, message: json?.message }
}
async function login(email, password = PASSWORD) {
  const r = await api(null, 'POST', '/api/identity/auth/login', { email, password })
  return r.data.token
}
const q = (o) => '?' + new URLSearchParams(Object.entries(o).filter(([, v]) => v !== undefined && v !== null)).toString()

// ---------------------------------------------------------------- lookups
async function dropdown(t, key) {
  const items = (await api(t, 'GET', `/api/masterdata/dropdowns/${key}${q({ pageSize: 100 })}`)).data.items
  return Object.fromEntries(items.map((i) => [i.label, i.value]))
}

// ---------------------------------------------------------------- roles
async function ensureRole(t, name, permissionCodes, allPerms) {
  const list = (await api(t, 'GET', `/api/identity/roles${q({ search: name, pageSize: 50 })}`)).data.items
  let role = list.find((r) => r.name === name)
  if (!role) role = (await api(t, 'POST', '/api/identity/roles', { name })).data
  const detail = (await api(t, 'GET', `/api/identity/roles/${role.id}`)).data
  const have = new Set(detail.permissions.map((p) => p.code))
  for (const code of permissionCodes) {
    if (have.has(code)) continue
    await api(t, 'POST', `/api/identity/roles/${role.id}/permissions`, { permissionId: allPerms[code] })
  }
  log(`  role ${name}: ${permissionCodes.length} permissions`)
  return role.id
}

// ---------------------------------------------------------------- users
async function ensureUser(t, email, roleIds) {
  let res = await api(t, 'POST', '/api/identity/users', { email, password: PASSWORD, roleIds }, { allow: [409] })
  let id = res.data?.id
  if (res.status === 409) {
    id = (await api(t, 'GET', `/api/identity/users${q({ search: email, pageSize: 5 })}`)).data.items.find((u) => u.email === email).id
    const user = (await api(t, 'GET', `/api/identity/users/${id}`)).data
    for (const roleId of roleIds) if (!user.roles.some((r) => r.id === roleId)) await api(t, 'POST', `/api/identity/users/${id}/roles`, { roleId })
  }
  out.users[email] = id
  return id
}

// ---------------------------------------------------------------- org / community / membership
async function ensureOrg(t, code, name, description) {
  const found = (await api(t, 'GET', `/api/organization/organizations${q({ search: code, pageSize: 20 })}`)).data.items.find((o) => o.code === code)
  return found ?? (await api(t, 'POST', '/api/organization/organizations', { code, name, description })).data
}
async function ensureCommunity(t, organizationId, code, name, description) {
  const found = (await api(t, 'GET', `/api/organization/communities${q({ search: code, organizationId, pageSize: 20 })}`)).data.items.find((c) => c.code === code)
  return found ?? (await api(t, 'POST', '/api/organization/communities', { organizationId, code, name, description })).data
}
async function member(t, orgId, userId, roleId, communityId) {
  const path = communityId
    ? `/api/organization/memberships/organizations/${orgId}/communities/${communityId}/direct`
    : `/api/organization/memberships/organizations/${orgId}/direct`
  await api(t, 'POST', path, { userId, roleId })
}

// ---------------------------------------------------------------- buildings / units
async function ensureBuilding(t, o, c, code, name) {
  const found = (await api(t, 'GET', `/api/resident/buildings${q({ organizationId: o, communityId: c, search: code })}`)).data.items.find((b) => b.code === code)
  return found ?? (await api(t, 'POST', '/api/resident/buildings', { organizationId: o, communityId: c, code, name })).data
}
async function ensureUnit(t, o, c, buildingId, unitNumber, floorNumber, unitTypeId, occupancyStatusId, areaSqFt) {
  const found = (await api(t, 'GET', `/api/resident/units${q({ organizationId: o, communityId: c, search: unitNumber })}`)).data.items.find(
    (u) => u.unitNumber === unitNumber && (u.buildingId ?? null) === (buildingId ?? null),
  )
  const body = { organizationId: o, communityId: c, buildingId, unitNumber, floorNumber, unitTypeId, occupancyStatusId, areaSqFt }
  if (!found) return (await api(t, 'POST', '/api/resident/units', body)).data
  // Flats seeded before billing existed get their area (needed for maintenance bills).
  if (areaSqFt && found.areaSqFt == null)
    return (await api(t, 'PUT', `/api/resident/units/${found.id}${q({ organizationId: o, communityId: c })}`, { ...body, floorNumber: found.floorNumber, unitTypeId: found.unitTypeId, occupancyStatusId: found.occupancyStatusId })).data
  return found
}

// ---------------------------------------------------------------- residents
async function findResident(t, o, c, firstName, lastName) {
  const items = (await api(t, 'GET', `/api/resident/residents${q({ organizationId: o, communityId: c, search: firstName, pageSize: 50 })}`)).data.items
  return items.find((r) => r.firstName === firstName && r.lastName === lastName)
}
async function transition(t, id, o, c, action, reason) {
  const path = `/api/resident/residents/${id}` + (action === 'deactivate' ? '' : `/${action}`) + q({ organizationId: o, communityId: c })
  await api(t, action === 'deactivate' ? 'DELETE' : 'POST', path, action === 'deactivate' ? undefined : reason ? { reason } : {})
}
async function assign(t, residentId, o, c, unitId, relationshipTypeId, isPrimaryContact) {
  const existing = (await api(t, 'GET', `/api/resident/residents/${residentId}/units${q({ organizationId: o, communityId: c })}`)).data
  if (existing.some((a) => a.unitId === unitId && a.isActive)) return
  await api(t, 'POST', `/api/resident/residents/${residentId}/units${q({ organizationId: o, communityId: c })}`, {
    unitId, relationshipTypeId, isPrimaryContact, startDate: new Date().toISOString().slice(0, 10), endDate: null,
  })
}

// ================================================================= main
const admin = await login(ADMIN.email, ADMIN.password)
log('1. Lookups')
const unitTypes = await dropdown(admin, 'unit-type')
const occupancy = await dropdown(admin, 'occupancy-status')
const residentTypes = await dropdown(admin, 'resident-type')
const relationships = await dropdown(admin, 'resident-relationship')
log('  ', { unitTypes: Object.keys(unitTypes), occupancy: Object.keys(occupancy), residentTypes: Object.keys(residentTypes), relationships: Object.keys(relationships) })

log('2. Roles')
const allPerms = Object.fromEntries((await api(admin, 'GET', `/api/identity/permissions${q({ pageSize: 100 })}`)).data.items.map((p) => [p.code, p.id]))
const RES = ['RESIDENTS_VIEW', 'RESIDENTS_VIEW_CONTACT', 'RESIDENTS_CREATE', 'RESIDENTS_UPDATE', 'RESIDENTS_APPROVE', 'RESIDENTS_REJECT', 'RESIDENTS_RESUBMIT', 'RESIDENTS_DEACTIVATE', 'RESIDENTS_REACTIVATE', 'RESIDENTS_ASSIGN_UNIT', 'RESIDENTS_REMOVE_UNIT']
out.roles.manager = await ensureRole(admin, 'Community Manager', [
  'ORGANIZATIONS_VIEW', 'COMMUNITIES_VIEW', 'BUILDINGS_VIEW', 'BUILDINGS_CREATE', 'BUILDINGS_UPDATE', 'BUILDINGS_DEACTIVATE',
  'UNITS_VIEW', 'UNITS_CREATE', 'UNITS_UPDATE', 'UNITS_DEACTIVATE', ...RES, 'RESIDENT_REPORTS_VIEW', 'LOOKUP_VALUES_VIEW',
  // Gate: records, daily help registry, and the gate desk (so a manager can cover the gate and handle alerts).
  'GATE_LOGS_VIEW', 'DAILY_HELP_MANAGE', 'GATE_ENTRY_MANAGE',
  // Helpdesk: sees and runs all tickets, and can take tickets themselves.
  'HELPDESK_VIEW', 'HELPDESK_MANAGE', 'HELPDESK_WORK',
  // Maintenance billing.
  'BILLING_VIEW', 'BILLING_MANAGE',
], allPerms)
// Maintenance staff (plumber, electrician…): work the helpdesk tickets assigned to them.
out.roles.technician = await ensureRole(admin, 'Maintenance Staff', ['ORGANIZATIONS_VIEW', 'COMMUNITIES_VIEW', 'BUILDINGS_VIEW', 'UNITS_VIEW', 'HELPDESK_WORK'], allPerms)
out.roles.guard = await ensureRole(admin, 'Security Guard', ['ORGANIZATIONS_VIEW', 'COMMUNITIES_VIEW', 'BUILDINGS_VIEW', 'UNITS_VIEW', 'RESIDENTS_VIEW', 'LOOKUP_VALUES_VIEW', 'GATE_ENTRY_MANAGE'], allPerms)
// Documented resident permissions (Dwar_android/README.md) + ORGANIZATIONS_VIEW, which the Resident API needs for its organization scope check.
out.roles.resident = await ensureRole(admin, 'Resident', ['RESIDENTS_CREATE', 'RESIDENTS_RESUBMIT', 'LOOKUP_VALUES_VIEW', 'ORGANIZATIONS_VIEW'], allPerms)
const adminRoleId = '10000000-0000-0000-0000-000000000001'

log('3. Users (password for all: ' + PASSWORD + ')')
const people = [
  ['manager@demo.local', out.roles.manager],
  ['guard.heights@demo.local', out.roles.guard],
  ['technician@demo.local', out.roles.technician],
  ['guard.gardens@demo.local', out.roles.guard],
  ['priya.sharma@demo.local', out.roles.resident],
  ['neha.sharma@demo.local', out.roles.resident],
  ['arjun.verma@demo.local', out.roles.resident],
  ['vikram.singh@demo.local', out.roles.resident],
  ['kavya.nair@demo.local', out.roles.resident],
  ['sunita.rao@demo.local', out.roles.resident],
]
for (const [email, roleId] of people) log('  ', email, await ensureUser(admin, email, [roleId]))
const adminId = (await api(admin, 'GET', '/api/identity/users/me')).data.id

log('4. Organization + communities (admin)')
const org = await ensureOrg(admin, 'DEMO-SUNRISE', 'Sunrise Residency Group', 'Demo organization for testing (safe to keep).')
out.org = org.id
const heights = await ensureCommunity(admin, org.id, 'DEMO-HEIGHTS', 'Sunrise Heights', '2 towers, apartments')
const gardens = await ensureCommunity(admin, org.id, 'DEMO-GARDENS', 'Sunrise Gardens', 'Villa community')
out.communities = { heights: heights.id, gardens: gardens.id }

log('5. Memberships')
await member(admin, org.id, adminId, adminRoleId, heights.id)
await member(admin, org.id, adminId, adminRoleId, gardens.id)
const U = out.users
await member(admin, org.id, U['manager@demo.local'], out.roles.manager)
await member(admin, org.id, U['manager@demo.local'], out.roles.manager, heights.id)
await member(admin, org.id, U['manager@demo.local'], out.roles.manager, gardens.id)
await member(admin, org.id, U['technician@demo.local'], out.roles.technician)
await member(admin, org.id, U['technician@demo.local'], out.roles.technician, heights.id)
await member(admin, org.id, U['technician@demo.local'], out.roles.technician, gardens.id)
await member(admin, org.id, U['guard.heights@demo.local'], out.roles.guard)
await member(admin, org.id, U['guard.heights@demo.local'], out.roles.guard, heights.id)
await member(admin, org.id, U['guard.gardens@demo.local'], out.roles.guard)
await member(admin, org.id, U['guard.gardens@demo.local'], out.roles.guard, gardens.id)
for (const email of ['priya.sharma@demo.local', 'neha.sharma@demo.local', 'arjun.verma@demo.local', 'vikram.singh@demo.local', 'kavya.nair@demo.local']) {
  await member(admin, org.id, U[email], out.roles.resident)
  await member(admin, org.id, U[email], out.roles.resident, heights.id)
}
await member(admin, org.id, U['sunita.rao@demo.local'], out.roles.resident)
await member(admin, org.id, U['sunita.rao@demo.local'], out.roles.resident, gardens.id)

log('6. Buildings + flats (as manager)')
const mgr = await login('manager@demo.local')
const H = heights.id, GD = gardens.id, O = org.id
const towerA = await ensureBuilding(mgr, O, H, 'DEMO-TA', 'Tower A')
const towerB = await ensureBuilding(mgr, O, H, 'DEMO-TB', 'Tower B')
const villas = await ensureBuilding(mgr, O, GD, 'DEMO-VB', 'Villa Block')
out.buildings = { towerA: towerA.id, towerB: towerB.id, villas: villas.id }
const apt = unitTypes['Apartment'], villa = unitTypes['Villa'], occ = occupancy['Occupied'], vac = occupancy['Vacant'], maint = occupancy['Under Maintenance']
const flats = [
  [H, towerA.id, 'A-101', '1', apt, occ, 1200], [H, towerA.id, 'A-102', '1', apt, occ, 1050], [H, towerA.id, 'A-201', '2', apt, vac, 1200], [H, towerA.id, 'A-202', '2', apt, maint, 1050],
  [H, towerB.id, 'B-101', '1', apt, vac, 950], [H, towerB.id, 'B-102', '1', apt, vac, 950], [H, null, 'CLUBHOUSE-1', 'G', unitTypes['Other'], vac, null],
  [GD, villas.id, 'V-01', 'G', villa, occ, 2400], [GD, villas.id, 'V-02', 'G', villa, vac, 2400],
]
// Last value: area in sq ft (maintenance is billed per sq ft; the clubhouse is not billed).
for (const [c, b, n, f, ty, oc, area] of flats) out.units[n] = (await ensureUnit(mgr, O, c, b, n, f, ty, oc, area)).id
log('  ', Object.keys(out.units).join(', '))

log('7. Residents')
// 7a. Self-registration through the resident app API, as the resident user.
async function selfRegister(email, communityId, first, last, phone, type) {
  const t = await login(email)
  const existing = (await api(t, 'GET', '/api/resident/me/overview', undefined, { allow: [404] })).data
  if (existing?.communityScopes?.some((x) => x.communityId === communityId)) return
  await api(t, 'POST', '/api/resident/me/community-registrations', {
    organizationId: O, communityId, firstName: first, lastName: last, email, phone, residentTypeId: residentTypes[type],
  })
}
await selfRegister('priya.sharma@demo.local', H, 'Priya', 'Sharma', '+919810000001', 'Owner')
await selfRegister('arjun.verma@demo.local', H, 'Arjun', 'Verma', '+919810000002', 'Tenant')
await selfRegister('vikram.singh@demo.local', H, 'Vikram', 'Singh', '+919810000003', 'Owner')
await selfRegister('kavya.nair@demo.local', H, 'Kavya', 'Nair', '+919810000004', 'Tenant')
await selfRegister('sunita.rao@demo.local', GD, 'Sunita', 'Rao', '+919810000005', 'Owner')
// 7b. Registered by the manager (linked to an existing login), and one without a login.
async function managerRegister(c, first, last, email, userId, type) {
  const found = await findResident(mgr, O, c, first, last)
  if (found) return found
  return (await api(mgr, 'POST', '/api/resident/residents', {
    organizationId: O, communityId: c, userId, firstName: first, lastName: last, email, phone: null, residentTypeId: residentTypes[type],
  })).data
}
await managerRegister(H, 'Neha', 'Sharma', 'neha.sharma@demo.local', U['neha.sharma@demo.local'], 'Family Member')
await managerRegister(H, 'Ramesh', 'Iyer', null, null, 'Owner')

// 7c. Approvals / rejections by the manager, and unit assignments.
const R = {}
for (const [c, f, l] of [[H, 'Priya', 'Sharma'], [H, 'Neha', 'Sharma'], [H, 'Arjun', 'Verma'], [H, 'Vikram', 'Singh'], [H, 'Kavya', 'Nair'], [H, 'Ramesh', 'Iyer'], [GD, 'Sunita', 'Rao']])
  R[`${f} ${l}`] = { ...(await findResident(mgr, O, c, f, l)), c }
const approve = async (n) => R[n].approvalStatus === 'PENDING' && (await transition(mgr, R[n].id, O, R[n].c, 'approve'))
for (const n of ['Priya Sharma', 'Neha Sharma', 'Arjun Verma', 'Ramesh Iyer', 'Sunita Rao']) await approve(n)
if (R['Kavya Nair'].approvalStatus === 'PENDING') await transition(mgr, R['Kavya Nair'].id, O, H, 'reject', 'Lease agreement not uploaded')
// Vikram Singh stays PENDING on purpose (approval queue demo).
await assign(mgr, R['Priya Sharma'].id, O, H, out.units['A-101'], relationships['Owner'], true)
await assign(mgr, R['Neha Sharma'].id, O, H, out.units['A-101'], relationships['Spouse'], false)
await assign(mgr, R['Arjun Verma'].id, O, H, out.units['A-102'], relationships['Tenant'], true)
await assign(mgr, R['Ramesh Iyer'].id, O, H, out.units['A-202'], relationships['Owner'], true)
await assign(mgr, R['Sunita Rao'].id, O, GD, out.units['V-01'], relationships['Owner'], true)
for (const [n, v] of Object.entries(R)) out.residents[n] = v.id

log('8. Departments + pending invitation (admin)')
for (const [code, name, sort] of [['DEMO-SECURITY', 'Security', 1], ['DEMO-MAINT', 'Maintenance', 2], ['DEMO-HOUSEKEEP', 'Housekeeping', 3]]) {
  const exists = (await api(admin, 'GET', `/api/masterdata/departments${q({ search: code })}`)).data.items.some((d) => d.code === code)
  if (!exists) await api(admin, 'POST', '/api/masterdata/departments', { code, name, sortOrder: sort })
  out.departments.push(code)
}
const invites = (await api(admin, 'GET', `/api/organization/memberships/organizations/${O}/invitations`)).data
if (!invites.some((i) => i.email === 'new.owner@demo.local' && i.status === 'Pending'))
  await api(admin, 'POST', `/api/organization/memberships/organizations/${O}/invitations`, {
    email: 'new.owner@demo.local', roleId: out.roles.resident, communityId: H, expiresInDays: 30,
  })

fs.writeFileSync(new URL('./demo-ids.json', import.meta.url), JSON.stringify(out, null, 2))
log('\nSEED DONE')
