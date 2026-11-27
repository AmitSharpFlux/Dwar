// In-memory stand-in for the Dwar gateway (http://localhost:5211), used while the real database is unreachable.
// Implements every endpoint the web app calls, with the same response envelope and shapes. State is per test run.
let n = 0
const id = (p) => `${p}-${(++n).toString().padStart(4, '0')}`
const now = () => new Date().toISOString()

export function createMockApi() {
  const ORG = 'org-sunrise', H = 'com-heights', G = 'com-gardens'
  const db = {
    permissions: [], roles: [], users: [], departments: [], lookupTypes: [], lookupValues: [],
    organizations: [], communities: [], memberships: [], invitations: [], buildings: [], units: [], residents: [], assignments: [], audit: [],
  }
  const perm = (code, name) => db.permissions.push({ id: id('perm'), code, name, isActive: true })
  ;[['USERS', 'Users'], ['DEPARTMENTS', 'Departments'], ['LOOKUP_TYPES', 'Lookup Types'], ['LOOKUP_VALUES', 'Lookup Values'], ['ORGANIZATIONS', 'Organizations'],
    ['COMMUNITIES', 'Communities'], ['BUILDINGS', 'Buildings'], ['UNITS', 'Units']].forEach(([c, nme]) =>
    ['VIEW', 'CREATE', 'UPDATE', 'DEACTIVATE'].forEach((v) => perm(`${c}_${v}`, `${v[0] + v.slice(1).toLowerCase()} ${nme}`)))
  ;['VIEW', 'VIEW_CONTACT', 'CREATE', 'UPDATE', 'APPROVE', 'REJECT', 'RESUBMIT', 'DEACTIVATE', 'REACTIVATE', 'ASSIGN_UNIT', 'REMOVE_UNIT'].forEach((v) => perm(`RESIDENTS_${v}`, `Residents ${v.toLowerCase().replace('_', ' ')}`))
  perm('RESIDENT_REPORTS_VIEW', 'View Resident Reports')
  const allCodes = db.permissions.map((p) => p.code)
  const role = (name, codes) => { const r = { id: id('role'), name, isActive: true, createdAt: now(), updatedAt: null, permissionIds: db.permissions.filter((p) => codes.includes(p.code)).map((p) => p.id) }; db.roles.push(r); return r }
  const admin = role('Admin', allCodes)
  const manager = role('Community Manager', allCodes.filter((c) => /^(BUILDINGS|UNITS|RESIDENT)/.test(c) || ['ORGANIZATIONS_VIEW', 'COMMUNITIES_VIEW', 'LOOKUP_VALUES_VIEW'].includes(c)))
  const guard = role('Security Guard', ['ORGANIZATIONS_VIEW', 'COMMUNITIES_VIEW', 'BUILDINGS_VIEW', 'UNITS_VIEW', 'RESIDENTS_VIEW', 'LOOKUP_VALUES_VIEW'])
  role('Resident', ['RESIDENTS_CREATE', 'RESIDENTS_RESUBMIT', 'LOOKUP_VALUES_VIEW', 'ORGANIZATIONS_VIEW'])
  const user = (email, roles) => { const u = { id: id('user'), email, isActive: true, roleIds: roles.map((r) => r.id), createdAt: now(), updatedAt: null }; db.users.push(u); return u }
  const adminUser = user('admin@dwar.local', [admin])
  user('manager@demo.local', [manager]); user('guard.heights@demo.local', [guard]); user('guard.gardens@demo.local', [guard])
  for (const e of ['priya.sharma', 'neha.sharma', 'arjun.verma', 'vikram.singh', 'kavya.nair', 'sunita.rao']) user(`${e}@demo.local`, [db.roles[3]])
  for (let i = 1; i <= 26; i++) user(`staff${String(i).padStart(2, '0')}@demo.local`, [guard])

  ;[['SECURITY', 'Security'], ['MAINT', 'Maintenance'], ['HOUSEKEEP', 'Housekeeping'], ['ACCOUNTS', 'Accounts'], ['FRONT', 'Front Office'], ['GARDEN', 'Gardening'],
    ['PLUMB', 'Plumbing'], ['ELEC', 'Electrical'], ['LIFT', 'Lift Operations'], ['PARK', 'Parking'], ['CLUB', 'Clubhouse'], ['WATER', 'Water Supply']].forEach(([c, nme], i) =>
    db.departments.push({ id: id('dep'), code: `DEMO-${c}`, name: nme, sortOrder: i + 1, isActive: i !== 11, createdAt: now(), updatedAt: null }))
  const lookup = (code, name, values) => {
    const t = { id: id('lt'), code, name, description: null, isActive: true, createdAt: now(), updatedAt: null }
    db.lookupTypes.push(t)
    values.forEach((label, i) => db.lookupValues.push({ id: id('lv'), lookupTypeId: t.id, code: label.toUpperCase().replace(/\W+/g, '_'), label, sortOrder: i + 1, isActive: true, createdAt: now(), updatedAt: null }))
    return t
  }
  lookup('UNIT_TYPE', 'Unit Type', ['Apartment', 'Villa', 'Independent House', 'Other'])
  lookup('OCCUPANCY_STATUS', 'Occupancy Status', ['Occupied', 'Vacant', 'Under Maintenance'])
  lookup('RESIDENT_TYPE', 'Resident Type', ['Owner', 'Tenant', 'Family Member', 'Other'])
  lookup('RESIDENT_RELATIONSHIP', 'Resident Relationship', ['Owner', 'Tenant', 'Spouse', 'Child', 'Parent', 'Other'])
  const lv = (typeCode, label) => db.lookupValues.find((v) => v.label === label && db.lookupTypes.find((t) => t.id === v.lookupTypeId).code === typeCode).id

  db.organizations.push({ id: ORG, code: 'DEMO-SUNRISE', name: 'Sunrise Residency Group', description: 'Demo organization', isActive: true, createdAt: now(), updatedAt: null })
  db.organizations.push({ id: 'org-old', code: 'DEMO-OLD', name: 'Old Estates Ltd', description: null, isActive: false, createdAt: now(), updatedAt: null })
  db.communities.push({ id: H, organizationId: ORG, code: 'DEMO-HEIGHTS', name: 'Sunrise Heights', description: '2 towers, apartments', isActive: true, createdAt: now(), updatedAt: null })
  db.communities.push({ id: G, organizationId: ORG, code: 'DEMO-GARDENS', name: 'Sunrise Gardens', description: 'Villa community', isActive: true, createdAt: now(), updatedAt: null })
  const statuses = [['40000000-0000-0000-0000-000000000002', 'ACTIVE', 'Active'], ['s-pending', 'PENDING', 'Pending'], ['s-suspended', 'SUSPENDED', 'Suspended'], ['s-revoked', 'REVOKED', 'Revoked']]
  db.users.slice(0, 10).forEach((u) => db.memberships.push({ id: id('mem'), scopeType: 'Organization', scopeId: ORG, organizationId: ORG, userId: u.id, roleId: u.roleIds[0], statusId: statuses[0][0], status: 'Active', createdAt: now() }))
  db.invitations.push({ id: id('inv'), organizationId: ORG, email: 'new.owner@demo.local', roleId: db.roles[3].id, communityId: H, status: 'Pending', expiresAt: new Date(Date.now() + 30 * 864e5).toISOString(), acceptedAt: null, createdAt: now() })

  const bld = (c, code, name, active = true) => { const b = { id: id('bld'), organizationId: ORG, communityId: c, code, name, isActive: active, createdAt: now() }; db.buildings.push(b); return b }
  const ta = bld(H, 'DEMO-TA', 'Tower A'), tb = bld(H, 'DEMO-TB', 'Tower B'), vb = bld(G, 'DEMO-VB', 'Villa Block'); bld(H, 'DEMO-TC', 'Tower C (old)', false)
  const unit = (c, b, num, floor, type, occ) => { const u = { id: id('unit'), organizationId: ORG, communityId: c, buildingId: b, unitNumber: num, floorNumber: floor, unitTypeId: lv('UNIT_TYPE', type), occupancyStatusId: lv('OCCUPANCY_STATUS', occ), isActive: true }; db.units.push(u); return u }
  for (let f = 1; f <= 6; f++) for (const s of ['01', '02', '03', '04']) unit(H, f <= 3 ? ta.id : tb.id, `${f <= 3 ? 'A' : 'B'}-${f}${s}`, String(f), 'Apartment', s === '01' ? 'Occupied' : s === '04' ? 'Under Maintenance' : 'Vacant')
  unit(H, null, 'CLUBHOUSE-1', 'G', 'Other', 'Vacant'); unit(G, vb.id, 'V-01', 'G', 'Villa', 'Occupied'); unit(G, vb.id, 'V-02', 'G', 'Villa', 'Vacant')
  const res = (c, first, last, email, status, type, userEmail) => {
    const r = { id: id('res'), userId: db.users.find((u) => u.email === userEmail)?.id ?? null, firstName: first, lastName: last, email, phone: email ? '+919810000001' : null,
      residentTypeId: lv('RESIDENT_TYPE', type), scopeId: id('scope'), organizationId: ORG, communityId: c, approvalStatus: status, isActive: true }
    db.residents.push(r); return r
  }
  const priya = res(H, 'Priya', 'Sharma', 'priya.sharma@demo.local', 'APPROVED', 'Owner', 'priya.sharma@demo.local')
  res(H, 'Neha', 'Sharma', 'neha.sharma@demo.local', 'APPROVED', 'Family Member', 'neha.sharma@demo.local')
  res(H, 'Arjun', 'Verma', 'arjun.verma@demo.local', 'APPROVED', 'Tenant', 'arjun.verma@demo.local')
  res(H, 'Vikram', 'Singh', 'vikram.singh@demo.local', 'PENDING', 'Owner', 'vikram.singh@demo.local')
  res(H, 'Kavya', 'Nair', 'kavya.nair@demo.local', 'REJECTED', 'Tenant', 'kavya.nair@demo.local')
  res(H, 'Ramesh', 'Iyer', null, 'APPROVED', 'Owner', null)
  res(G, 'Sunita', 'Rao', 'sunita.rao@demo.local', 'APPROVED', 'Owner', 'sunita.rao@demo.local')
  db.assignments.push({ id: id('asg'), residentId: priya.id, unitId: db.units[0].id, relationshipTypeId: lv('RESIDENT_RELATIONSHIP', 'Owner'), isPrimaryContact: true, startDate: '2026-11-01', endDate: null, isActive: true })
  const audit = (action, residentId, before, after) => db.audit.unshift({ id: id('aud'), organizationId: ORG, communityId: H, action, actorUserId: adminUser.id, residentId, unitId: null, assignmentId: null, beforeValues: before && JSON.stringify(before), afterValues: after && JSON.stringify(after), occurredAt: now() })
  db.residents.filter((r) => r.communityId === H).forEach((r) => audit('resident.registration.submitted', r.id, null, { status: 'PENDING' }))
  audit('resident.registration.approved', priya.id, { status: 'PENDING' }, { status: 'APPROVED' })
  audit('resident.unit.assigned', priya.id, null, { unit: 'A-101' })

  // ------------------------------------------------------------------ helpers
  const ok = (data, message = null, status = 200) => ({ status, body: { success: true, data, message, errors: null } })
  const fail = (status, message, errors = null) => ({ status, body: { success: false, data: null, message, errors } })
  const page = (items, q) => {
    const p = Number(q.get('page') ?? 1), s = Number(q.get('pageSize') ?? 20)
    return { items: items.slice((p - 1) * s, p * s), totalCount: items.length, page: p, pageSize: s }
  }
  const search = (items, q, ...fields) => {
    const s = (q.get('search') ?? '').trim().toLowerCase()
    return s ? items.filter((x) => fields.some((f) => String(x[f] ?? '').toLowerCase().includes(s))) : items
  }
  const activeFilter = (items, q) => (q.get('includeInactive') === 'true' ? items : items.filter((x) => x.isActive))
  const roleDto = (r) => ({ id: r.id, name: r.name, isActive: r.isActive, createdAt: r.createdAt, updatedAt: r.updatedAt })
  const userDto = (u) => ({ id: u.id, email: u.email, isActive: u.isActive, roles: u.roleIds.map((rid) => db.roles.find((r) => r.id === rid)).filter(Boolean).map((r) => ({ id: r.id, name: r.name })), createdAt: u.createdAt, updatedAt: u.updatedAt })
  const dd = (items, q, label, value = 'id') => {
    const ids = q.get('ids')
    if (ids != null) { const set = ids.split(','); const found = items.filter((x) => set.includes(x[value])).map((x) => ({ value: x[value], label: x[label] })); return { items: found, totalCount: found.length, page: 1, pageSize: Math.max(1, found.length) } }
    const s = (q.get('search') ?? '').toLowerCase()
    return page(items.filter((x) => x.isActive !== false && String(x[label]).toLowerCase().includes(s)).map((x) => ({ value: x[value], label: x[label] })), q)
  }
  const crud = (arr, prefix, label, dupField) => ({
    create(body) { if (dupField && arr.some((x) => String(x[dupField]).toUpperCase() === String(body[dupField]).toUpperCase())) return fail(409, `The ${label.toLowerCase()} code already exists or the request is invalid.`); const x = { id: id(prefix), isActive: true, createdAt: now(), updatedAt: null, ...body }; if (x.code) x.code = x.code.toUpperCase(); arr.push(x); return ok(x, `${label} created.`, 201) },
    update(xid, body) { const x = arr.find((y) => y.id === xid); if (!x) return fail(404, `${label} not found.`); if (dupField && arr.some((y) => y.id !== xid && String(y[dupField]).toUpperCase() === String(body[dupField]).toUpperCase())) return fail(409, `The ${label.toLowerCase()} code already exists or the request is invalid.`); Object.assign(x, body, { updatedAt: now() }); return ok(x, `${label} updated.`) },
    setActive(xid, v) { const x = arr.find((y) => y.id === xid); if (!x) return fail(404, `${label} not found.`); x.isActive = v; return ok({ id: xid }, `${label} ${v ? 'reactivated' : 'deactivated'}.`) },
    get(xid) { const x = arr.find((y) => y.id === xid); return x ? ok(x) : fail(404, `${label} not found.`) },
  })
  const deps = crud(db.departments, 'dep', 'Department', 'code'), lts = crud(db.lookupTypes, 'lt', 'Lookup type', 'code'), lvs = crud(db.lookupValues, 'lv', 'Lookup value', null)
  const orgs = crud(db.organizations, 'org', 'Organization', 'code'), coms = crud(db.communities, 'com', 'Community', 'code')
  const blds = crud(db.buildings, 'bld', 'Building', 'code'), units = crud(db.units, 'unit', 'Unit', null)
  const withOrgName = (c) => ({ ...c, organizationName: db.organizations.find((o) => o.id === c.organizationId)?.name ?? '' })

  // ------------------------------------------------------------------ router
  function handle(method, url, body) {
    const u = new URL(url), q = u.searchParams, p = u.pathname
    let m
    // identity
    if (p === '/api/identity/auth/login') {
      const usr = db.users.find((x) => x.email === body?.email)
      return usr && body.password !== 'wrong' && usr.isActive ? ok({ token: `mock.${usr.id}`, expiresAt: new Date(Date.now() + 36e5).toISOString() }, 'Login successful.') : fail(401, 'Invalid email or password.')
    }
    if (p === '/api/identity/users/me') return ok({ id: adminUser.id, email: adminUser.email, roles: ['Admin'], permissions: allCodes })
    if (p === '/api/identity/users' && method === 'GET') return ok(page(search(db.users, q, 'email').map(userDto), q))
    if (p === '/api/identity/users' && method === 'POST') {
      if (db.users.some((x) => x.email === body.email)) return fail(409, 'An account with this email already exists.')
      if ((body.password ?? '').length < 8) return fail(400, 'Validation failed.', ["The field Password must be a string or array type with a minimum length of '8'."])
      const x = user(body.email, db.roles.filter((r) => body.roleIds?.includes(r.id))); return ok(userDto(x), 'User created.', 201)
    }
    if ((m = p.match(/^\/api\/identity\/users\/([^/]+)$/))) { const x = db.users.find((y) => y.id === m[1]); if (!x) return fail(404, 'User not found.'); if (method === 'PUT') { x.isActive = body.isActive } return ok(userDto(x), method === 'PUT' ? 'User updated.' : null) }
    if ((m = p.match(/^\/api\/identity\/users\/([^/]+)\/roles(?:\/([^/]+))?$/))) { const x = db.users.find((y) => y.id === m[1]); if (method === 'POST') { if (!x.roleIds.includes(body.roleId)) x.roleIds.push(body.roleId); return ok({}, 'Role assigned.') } x.roleIds = x.roleIds.filter((r) => r !== m[2]); return ok({}, 'Role removed.') }
    if (p === '/api/identity/roles' && method === 'GET') return ok(page(search(db.roles, q, 'name').map(roleDto), q))
    if (p === '/api/identity/roles' && method === 'POST') { if (db.roles.some((r) => r.name.toLowerCase() === body.name.toLowerCase())) return fail(409, 'Role name already exists or is invalid.'); return ok(roleDto(role(body.name, [])), 'Role created.', 201) }
    if ((m = p.match(/^\/api\/identity\/roles\/([^/]+)$/))) {
      const r = db.roles.find((y) => y.id === m[1]); if (!r) return fail(404, 'Role not found.')
      if (method === 'PUT') Object.assign(r, { name: body.name, isActive: body.isActive, updatedAt: now() })
      if (method === 'DELETE') r.isActive = false
      return ok({ ...roleDto(r), permissions: db.permissions.filter((x) => r.permissionIds.includes(x.id)).map(({ id: pid, code, name }) => ({ id: pid, code, name })) }, method === 'PUT' ? 'Role updated.' : method === 'DELETE' ? 'Role deactivated.' : null)
    }
    if ((m = p.match(/^\/api\/identity\/roles\/([^/]+)\/permissions(?:\/([^/]+))?$/))) { const r = db.roles.find((y) => y.id === m[1]); if (method === 'POST') { r.permissionIds.push(body.permissionId); return ok({}, 'Permission assigned.') } r.permissionIds = r.permissionIds.filter((x) => x !== m[2]); return ok({}, 'Permission removed.') }
    if (p === '/api/identity/permissions') return ok(page(search(db.permissions, q, 'code', 'name'), q))
    if ((m = p.match(/^\/api\/identity\/dropdowns\/(\w+)$/))) return ok(m[1] === 'users' ? dd(db.users, q, 'email') : m[1] === 'roles' ? dd(db.roles, q, 'name') : dd(db.permissions, q, 'name'))
    // master data
    if (p === '/api/masterdata/departments') return method === 'POST' ? (body.sortOrder < 0 ? fail(400, 'Validation failed.', ['The field SortOrder must be between 0 and 100000.']) : deps.create(body)) : ok(page(search(activeFilter(db.departments, q), q, 'code', 'name'), q))
    if ((m = p.match(/^\/api\/masterdata\/departments\/([^/]+)(\/reactivate)?$/))) return m[2] ? deps.setActive(m[1], true) : method === 'PUT' ? deps.update(m[1], body) : method === 'DELETE' ? deps.setActive(m[1], false) : deps.get(m[1])
    if (p === '/api/masterdata/lookup-types') return method === 'POST' ? lts.create(body) : ok(page(search(activeFilter(db.lookupTypes, q), q, 'code', 'name'), q))
    if ((m = p.match(/^\/api\/masterdata\/lookup-types\/([^/]+)(\/reactivate)?$/))) return m[2] ? lts.setActive(m[1], true) : method === 'PUT' ? lts.update(m[1], body) : method === 'DELETE' ? lts.setActive(m[1], false) : lts.get(m[1])
    if (p === '/api/masterdata/lookup-values') return method === 'POST' ? lvs.create(body) : ok(page(search(activeFilter(db.lookupValues.filter((v) => v.lookupTypeId === q.get('lookupTypeId')), q), q, 'code', 'label'), q))
    if ((m = p.match(/^\/api\/masterdata\/lookup-values\/([^/]+)(\/reactivate)?$/))) return m[2] ? lvs.setActive(m[1], true) : method === 'PUT' ? lvs.update(m[1], body) : method === 'DELETE' ? lvs.setActive(m[1], false) : lvs.get(m[1])
    if ((m = p.match(/^\/api\/masterdata\/dropdowns\/(.+)$/))) {
      if (m[1] === 'departments') return ok(dd(db.departments, q, 'name'))
      const t = db.lookupTypes.find((x) => x.code === m[1].toUpperCase().replace(/-/g, '_'))
      return t ? ok(dd(db.lookupValues.filter((v) => v.lookupTypeId === t.id), q, 'label')) : fail(404, `No active dropdown source found for key '${m[1]}'.`)
    }
    // organization
    if (p === '/api/organization/organizations') return method === 'POST' ? orgs.create(body) : ok(page(search(activeFilter(db.organizations, q), q, 'code', 'name'), q))
    if ((m = p.match(/^\/api\/organization\/organizations\/([^/]+)(\/reactivate)?$/))) return m[2] ? orgs.setActive(m[1], true) : method === 'PUT' ? orgs.update(m[1], body) : method === 'DELETE' ? orgs.setActive(m[1], false) : orgs.get(m[1])
    if (p === '/api/organization/communities') return method === 'POST' ? (body.organizationId ? coms.create(body) : fail(400, 'Select an organization.')) : ok(page(search(activeFilter(db.communities, q), q, 'code', 'name').map(withOrgName), q))
    if ((m = p.match(/^\/api\/organization\/communities\/([^/]+)(\/reactivate)?$/))) { const r = m[2] ? coms.setActive(m[1], true) : method === 'PUT' ? coms.update(m[1], body) : method === 'DELETE' ? coms.setActive(m[1], false) : coms.get(m[1]); if (r.body.data?.organizationId) r.body.data = withOrgName(r.body.data); return r }
    if (p === '/api/organization/dropdowns/organizations') return ok(dd(db.organizations, q, 'name'))
    if (p === '/api/organization/dropdowns/communities') return ok(dd(db.communities.filter((c) => c.organizationId === q.get('organizationId')), q, 'name'))
    if (p === '/api/organization/dashboard/summary') {
      const o = db.organizations.find((x) => x.id === q.get('organizationId')), c = db.communities.find((x) => x.id === q.get('communityId'))
      return ok({ organizationId: o.id, organizationName: o.name, communityId: c?.id ?? null, communityName: c?.name ?? null, activeCommunityCount: db.communities.filter((x) => x.isActive && x.organizationId === o.id).length, activeMembershipCount: db.memberships.length })
    }
    if (p === '/api/organization/memberships/statuses') return ok(statuses.map(([sid, code, name]) => ({ id: sid, code, name })))
    if ((m = p.match(/^\/api\/organization\/memberships\/organizations\/([^/]+)$/))) return ok(db.memberships.filter((x) => x.organizationId === m[1]))
    if ((m = p.match(/^\/api\/organization\/memberships\/organizations\/([^/]+)\/(?:communities\/[^/]+\/)?direct$/))) { db.memberships.push({ id: id('mem'), scopeType: 'Organization', scopeId: m[1], organizationId: m[1], userId: body.userId, roleId: body.roleId, statusId: statuses[0][0], status: 'Active', createdAt: now() }); return ok({}, 'Membership assigned.') }
    if ((m = p.match(/^\/api\/organization\/memberships\/organizations\/([^/]+)\/([^/]+)\/status$/))) {
      const mem = db.memberships.find((x) => x.id === m[2]); if (mem.userId === adminUser.id) return fail(409, 'You cannot remove your own active tenant access.')
      const st = statuses.find((s) => s[0] === body.statusId); mem.statusId = st[0]; mem.status = st[2]; return ok({}, 'Membership status updated.')
    }
    if ((m = p.match(/^\/api\/organization\/memberships\/organizations\/([^/]+)\/invitations$/))) {
      if (method === 'GET') return ok(db.invitations.filter((x) => x.organizationId === m[1]))
      const inv = { id: id('inv'), organizationId: m[1], email: body.email, roleId: body.roleId, communityId: body.communityId ?? null, status: 'Pending', expiresAt: new Date(Date.now() + 7 * 864e5).toISOString(), acceptedAt: null, createdAt: now() }
      db.invitations.unshift(inv); return ok({ id: inv.id, token: 'A1B2C3D4E5F6A7B8C9D0E1F2A3B4C5D6E7F8A9B0C1D2E3F4A5B6C7D8E9F0A1B2', expiresAt: inv.expiresAt }, 'Invitation created.')
    }
    if ((m = p.match(/^\/api\/organization\/memberships\/organizations\/[^/]+\/invitations\/([^/]+)(\/regenerate)?$/))) {
      const inv = db.invitations.find((x) => x.id === m[1]); if (m[2]) return ok({ id: inv.id, token: 'F0E1D2C3B4A5968778695A4B3C2D1E0F0E1D2C3B4A5968778695A4B3C2D1E0F', expiresAt: inv.expiresAt }, 'New invitation link created.')
      inv.status = 'Revoked'; return ok({ id: inv.id }, 'Invitation revoked.')
    }
    // resident
    const inScope = (x) => x.organizationId === q.get('organizationId') && x.communityId === q.get('communityId')
    if (p === '/api/resident/buildings') return method === 'POST' ? blds.create(body) : ok(page(search(activeFilter(db.buildings.filter(inScope), q), q, 'code', 'name'), q))
    if ((m = p.match(/^\/api\/resident\/buildings\/([^/]+)(\/reactivate)?$/))) return m[2] ? blds.setActive(m[1], true) : method === 'PUT' ? blds.update(m[1], body) : method === 'DELETE' ? blds.setActive(m[1], false) : blds.get(m[1])
    if (p === '/api/resident/units') return method === 'POST' ? units.create(body) : ok(page(search(activeFilter(db.units.filter(inScope), q), q, 'unitNumber'), q))
    if ((m = p.match(/^\/api\/resident\/units\/([^/]+)(\/reactivate)?$/))) return m[2] ? units.setActive(m[1], true) : method === 'PUT' ? units.update(m[1], body) : method === 'DELETE' ? units.setActive(m[1], false) : units.get(m[1])
    if (p === '/api/resident/dropdowns/buildings') return ok(dd(db.buildings.filter(inScope), q, 'name'))
    if (p === '/api/resident/dropdowns/units') return ok(dd(db.units.filter(inScope), q, 'unitNumber'))
    if (p === '/api/resident/residents' && method === 'GET') return ok(page(search(db.residents.filter(inScope), q, 'firstName', 'lastName'), q))
    if (p === '/api/resident/residents' && method === 'POST') { const r = res(body.communityId, body.firstName, body.lastName, body.email, 'PENDING', 'Owner', null); r.residentTypeId = body.residentTypeId; audit('resident.registration.submitted', r.id, null, { status: 'PENDING' }); return ok(r, 'Registration successful.', 201) }
    if ((m = p.match(/^\/api\/resident\/residents\/([^/]+)\/units(?:\/([^/]+))?$/))) {
      if (method === 'GET') return ok(db.assignments.filter((a) => a.residentId === m[1] && a.isActive))
      if (method === 'DELETE') { db.assignments.find((a) => a.id === m[2]).isActive = false; return ok({}) }
      if (db.assignments.some((a) => a.residentId === m[1] && a.unitId === body.unitId && a.isActive)) return fail(409, 'Assignment is invalid.')
      const a = { id: id('asg'), residentId: m[1], ...body, isActive: true }; db.assignments.push(a); return ok(a)
    }
    if ((m = p.match(/^\/api\/resident\/residents\/([^/]+)(?:\/(approve|reject|resubmit|reactivate))?$/))) {
      const r = db.residents.find((x) => x.id === m[1]); if (!r) return fail(404, 'Resident not found.')
      if (method === 'GET') return ok(r)
      if (method === 'PUT') { Object.assign(r, body); return ok(r) }
      const next = { approve: 'APPROVED', reject: 'REJECTED', resubmit: 'PENDING', reactivate: 'APPROVED' }[m[2]] ?? 'INACTIVE'
      if (m[2] === 'reject' && !body?.reason) return fail(400, 'Validation failed.')
      const before = r.approvalStatus; r.approvalStatus = next; audit(`resident.registration.${next.toLowerCase()}`, r.id, { status: before }, { status: next }); return ok({ id: r.id })
    }
    if (p === '/api/resident/reports/community-summary') {
      const us = db.units.filter((x) => inScope(x) && x.isActive), rs = db.residents.filter(inScope)
      return ok({ totalUnits: us.length, occupiedUnits: us.filter((x) => x.occupancyStatusId === lv('OCCUPANCY_STATUS', 'Occupied')).length, vacantUnits: us.filter((x) => x.occupancyStatusId === lv('OCCUPANCY_STATUS', 'Vacant')).length,
        activeResidents: rs.filter((x) => x.approvalStatus === 'APPROVED').length, pendingApprovals: rs.filter((x) => x.approvalStatus === 'PENDING').length, owners: 3, tenants: 1, residentsByBuilding: [] })
    }
    if (p === '/api/resident/audit-events/actions') return ok([...new Set(db.audit.map((a) => a.action))])
    if (p === '/api/resident/audit-events') return ok(page(db.audit.filter((a) => inScope(a) && (!q.get('action') || a.action === q.get('action'))), q))
    return fail(404, `Mock API: no route for ${method} ${p}`)
  }

  return {
    db, ids: { ORG, H, G, adminUser },
    async route(route) {
      const req = route.request()
      let body = null
      try { body = req.postDataJSON() } catch { body = null }
      const r = handle(req.method(), req.url(), body)
      await route.fulfill({ status: r.status, contentType: 'application/json', body: JSON.stringify(r.body) })
    },
  }
}
