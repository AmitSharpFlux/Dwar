// Full UI test of every page of the Dwar web app, against an in-memory API (the real database is unreachable).
// Per page: render, errors, horizontal overflow (desktop + phone), control-size consistency, accessibility (axe), screenshots.
// Then every interaction with its expected popup.
import { chromium } from 'playwright'
import AxeBuilder from '@axe-core/playwright'
import fs from 'node:fs'
import { createMockApi } from './mock-api.mjs'

const BASE = 'http://localhost:5173'
const OUT = new URL('./out/ui-suite/', import.meta.url).pathname.replace(/^\/(\w:)/, '$1')
fs.rmSync(OUT, { recursive: true, force: true })
fs.mkdirSync(OUT + 'shots', { recursive: true })
const results = []
let area = ''
const record = (name, ok, detail = '') => {
  results.push({ area, name, ok: ok === true ? 'PASS' : ok === 'WARN' ? 'WARN' : 'FAIL', detail })
  console.log(`${ok === true ? 'PASS' : ok === 'WARN' ? 'WARN' : 'FAIL'} [${area}] ${name}${detail ? ' — ' + detail : ''}`)
}

const browser = await chromium.launch()
let api, ctx, page, pageErrors, consoleErrors, missingRoutes
async function newSession({ width = 1440, height = 900, loggedIn = true } = {}) {
  if (ctx) await ctx.close()
  api = createMockApi()
  ctx = await browser.newContext({ viewport: { width, height } })
  page = await ctx.newPage()
  page.setDefaultTimeout(8000)
  pageErrors = []; consoleErrors = []; missingRoutes = []
  page.on('pageerror', (e) => pageErrors.push(String(e).slice(0, 200)))
  page.on('console', (m) => { if (m.type() === 'error' && !m.text().includes('[API ERROR]') && !m.text().includes('Failed to load resource')) consoleErrors.push(m.text().slice(0, 200)) })
  await page.route('http://localhost:5211/**', async (route) => {
    await api.route(route)
    if (route.request().url() && (await Promise.resolve(true))) {
      const probe = api.db && null; void probe
    }
  })
  page.on('response', async (r) => {
    if (r.url().startsWith('http://localhost:5211') && r.status() === 404) {
      const b = await r.text().catch(() => '')
      if (b.includes('Mock API: no route')) missingRoutes.push(JSON.parse(b).message)
    }
  })
  await page.goto(BASE + '/login')
  await page.evaluate(([logged, ORG, H, codes]) => {
    localStorage.setItem('dwar.language', 'en')
    if (logged) {
      localStorage.setItem('dwar-auth', JSON.stringify({ state: { token: 'mock', expiresAt: new Date(Date.now() + 36e5).toISOString(), currentUser: { id: 'u', email: 'admin@dwar.local', roles: ['Admin'], permissions: codes } }, version: 0 }))
      localStorage.setItem('dwar-tenant-context', JSON.stringify({ state: { organizationId: ORG, communityId: H }, version: 0 }))
    } else localStorage.removeItem('dwar-auth')
  }, [loggedIn, api.ids.ORG, api.ids.H, api.db.permissions.map((p) => p.code)])
}
const main = () => page.locator('main')
const settle = async (ms = 300) => { await page.waitForLoadState('networkidle').catch(() => {}); await page.waitForTimeout(ms) }
const go = async (path) => { await page.goto(BASE + path); await settle(400) }
const row = (text) => main().locator('tbody tr', { hasText: text }).first()

/** Waits for a centred popup (Success/Error/question) whose text matches, then closes it. */
async function popup(name, kind, match, act) {
  try {
    await act()
    const role = kind === 'success' ? 'dialog' : 'alertdialog'
    const dlg = page.getByRole(role).filter({ hasText: match }).last()
    await dlg.waitFor({ timeout: 6000 })
    const text = (await dlg.innerText()).replace(/\s+/g, ' ').trim()
    if (kind !== 'confirm') await dlg.getByRole('button').first().click()
    await page.waitForTimeout(250)
    record(name, true, text.slice(0, 110))
    return true
  } catch (e) {
    const visible = (await page.locator('[role=dialog],[role=alertdialog]').allInnerTexts().catch(() => [])).join(' | ').replace(/\s+/g, ' ')
    record(name, false, `expected ${kind} popup /${match.source ?? match}/; visible: [${visible.slice(0, 120)}] ${String(e.message).split('\n')[0].slice(0, 100)}`)
    await page.screenshot({ path: `${OUT}shots/FAIL-${area}-${name}`.replace(/[^\w\-:\\/.]+/g, '_') + '.png' }).catch(() => {})
    await page.keyboard.press('Escape').catch(() => {})
    return false
  }
}
async function pick(combo, search, text = search) {
  await combo.click(); await combo.fill(search)
  const listId = await combo.getAttribute('aria-controls')
  await page.locator(`[id="${listId}"] [role=option]`, { hasText: text }).first().locator('button').click()
}
const field = (n) => main().locator(`[name="${n}"]`)

// =====================================================================================================
// PART 1 — every page: render, errors, overflow, consistency, accessibility, screenshots
// =====================================================================================================
const PAGES = [
  ['Dashboard', '/', /Sunrise Residency Group/],
  ['Memberships', '/memberships', /Memberships/],
  ['Buildings', '/buildings', /Buildings/],
  ['Building — new', '/buildings/new', /Create building/],
  ['Building — edit', '/buildings/{building}', /Edit building/],
  ['Units', '/units', /Units/],
  ['Unit — new', '/units/new', /Create unit/],
  ['Unit — edit', '/units/{unit}', /Edit unit/],
  ['Residents', '/residents', /Residents/],
  ['Resident — register', '/residents/new', /Register resident/],
  ['Resident — view', '/residents/{resident}', /Priya Sharma/],
  ['Resident reports', '/resident-reports', /Resident reports/],
  ['Activity log', '/activity-log', /Activity log/],
  ['Communities', '/communities', /Communities/],
  ['Community — new', '/communities/new', /Create community/],
  ['Community — edit', '/communities/{community}', /Edit community/],
  ['Organizations', '/organizations', /Organizations/],
  ['Organization — new', '/organizations/new', /Create organization/],
  ['Organization — edit', '/organizations/{org}', /Edit organization/],
  ['Users', '/users', /Users/],
  ['User — new', '/users/new', /Create user/],
  ['User — manage', '/users/{user}', /Manage user/],
  ['Roles', '/roles', /Roles/],
  ['Role — new', '/roles/new', /Create role/],
  ['Role — manage', '/roles/{role}', /Manage role/],
  ['Permissions', '/permissions', /Permissions/],
  ['Departments', '/departments', /Departments/],
  ['Department — new', '/departments/new', /Create department/],
  ['Department — edit', '/departments/{department}', /Edit department/],
  ['Lookup types', '/lookup-types', /Lookup management/],
  ['Lookup type — new', '/lookup-types/new', /Create lookup type/],
  ['Lookup values', '/lookup-types/{lookupType}/values', /Unit Type/],
  ['Lookup value — new', '/lookup-types/{lookupType}/values/new', /Create lookup value/],
  ['Profile', '/profile', /My profile/],
  ['Forbidden', '/forbidden', /permission/],
]
const axeSummary = {}
for (const [width, height, label] of [[1440, 900, 'desktop'], [390, 844, 'phone']]) {
  await newSession({ width, height })
  const ids = {
    building: api.db.buildings[0].id, unit: api.db.units[0].id, resident: api.db.residents[0].id, community: api.db.communities[0].id, org: api.db.organizations[0].id,
    user: api.db.users[1].id, role: api.db.roles[1].id, department: api.db.departments[0].id, lookupType: api.db.lookupTypes[0].id,
  }
  for (const [name, rawPath, heading] of PAGES) {
    area = `${label}: ${name}`
    const path = rawPath.replace(/\{(\w+)\}/g, (_, k) => ids[k])
    pageErrors.length = 0; consoleErrors.length = 0; missingRoutes.length = 0
    await go(path)
    await page.waitForTimeout(400)
    const mainText = (await main().innerText().catch(() => '')).replace(/\s+/g, ' ')
    const ok = heading.test(mainText) && !page.url().includes('/login')
    if (label === 'desktop' || !ok) record('renders', ok, ok ? mainText.slice(0, 70) : `url ${page.url()} text "${mainText.slice(0, 90)}"`)
    if (pageErrors.length || consoleErrors.length) record('no JS / console errors', false, [...pageErrors, ...consoleErrors].join(' | '))
    if (missingRoutes.length) record('all API calls answered', false, [...new Set(missingRoutes)].join(' | '))
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)
    if (overflow > 1) record('no horizontal page scroll', false, `page is ${overflow}px wider than the screen`)
    if (label === 'desktop') {
      const sizes = await page.evaluate(() => {
        const vis = (e) => e.offsetParent !== null && e.getBoundingClientRect().height > 0
        const out = []
        for (const e of document.querySelectorAll('main button, main a.btn, main input:not([type=checkbox]):not([type=radio]), main select')) {
          if (!vis(e)) continue
          const h = Math.round(e.getBoundingClientRect().height)
          const inTable = !!e.closest('td'), inPager = !!e.closest('nav[aria-label]'), inDropdown = !!e.closest('[role=listbox]')
          const expected = inDropdown ? null : inPager ? [36] : inTable ? [32] : [40]
          if (expected && !expected.includes(h)) out.push(`${e.tagName.toLowerCase()}${e.textContent?.trim() ? ` "${e.textContent.trim().slice(0, 20)}"` : e.getAttribute('name') ? `[${e.getAttribute('name')}]` : ''}=${h}px`)
        }
        return out
      })
      if (sizes.length) record('consistent control sizes', 'WARN', sizes.slice(0, 6).join(', '))
      const axe = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa']).include('main').analyze()
      for (const v of axe.violations) {
        axeSummary[v.id] ??= { impact: v.impact, help: v.help, pages: new Set(), sample: v.nodes[0]?.target.join(' ') }
        axeSummary[v.id].pages.add(name)
      }
      if (axe.violations.length) record('accessibility (axe)', axe.violations.some((v) => ['critical', 'serious'].includes(v.impact)) ? false : 'WARN', axe.violations.map((v) => `${v.id}(${v.impact}) ×${v.nodes.length}`).join(', '))
    }
    await page.screenshot({ path: `${OUT}shots/${label}-${name.replace(/\W+/g, '_')}.png`, fullPage: true })
  }
}

// =====================================================================================================
// PART 2 — interactions and popups
// =====================================================================================================
await newSession({ loggedIn: false })
area = 'Login'
await go('/login')
await popup('empty form → validation popup', 'error', /Email: This field is required/, () => page.getByRole('button', { name: 'Sign in' }).click())
await page.locator('input[type=email]').fill('admin@dwar.local'); await page.locator('input[type=password]').fill('wrong')
await popup('wrong password → error popup', 'error', /Invalid email or password/, () => page.getByRole('button', { name: 'Sign in' }).click())
await page.locator('input[type=password]').fill('Admin@12345')
await popup('sign in → welcome popup', 'success', /Welcome, admin@dwar.local/, () => page.getByRole('button', { name: 'Sign in' }).click())
await settle()
record('lands on dashboard after sign in', new URL(page.url()).pathname === '/', page.url())

area = 'Header'
const ctxCombos = page.locator('header [aria-label="Tenant context"] [role=combobox]')
await popup('choose organization → info popup', 'success', /Organization switched to Sunrise Residency Group/, () => pick(ctxCombos.nth(0), 'Sunrise'))
await popup('choose community → info popup', 'success', /Community switched to Sunrise Heights/, () => pick(ctxCombos.nth(1), 'Heights'))
await settle()
record('dashboard shows summary', /Active communities\s*2/.test(await main().innerText()), (await main().innerText()).replace(/\s+/g, ' ').slice(0, 90))
await page.locator('aside').getByRole('button', { name: 'Toggle side menu' }).click()
await page.waitForTimeout(600)
record('sidebar collapses', (await page.locator('aside').first().evaluate((e) => e.offsetWidth)) < 100)
await page.locator('aside').getByRole('button', { name: 'Toggle side menu' }).click()

// ---------------------------------------------------------------- list behaviours (search, pager, inactive)
area = 'Lists'
await go('/users')
record('users list paginates (36 users → 2 pages)', /Showing 1–20 of 36/.test(await main().innerText()))
await main().getByRole('button', { name: 'Page 2' }).click(); await settle()
record('page 2 shows remaining users', /Showing 21–36 of 36/.test(await main().innerText()) && (await main().locator('tbody tr').count()) === 16)
await main().getByRole('button', { name: 'Previous' }).click(); await settle()
record('Previous returns to page 1', /Showing 1–20 of 36/.test(await main().innerText()))
await main().getByLabel('Search users by email').fill('guard.heights'); await settle(700)
record('search filters rows', (await main().locator('tbody tr').count()) === 1)
await main().getByLabel('Search users by email').fill('zzz-nothing'); await settle(700)
record('search with no match shows empty state', /No users found/.test(await main().innerText()))
await go('/departments')
record('inactive department hidden by default', !(await main().innerText()).includes('Water Supply'))
await main().getByLabel('Show inactive').check(); await settle()
record('Show inactive reveals it with Inactive badge', /Water Supply[\s\S]*Inactive/.test(await row('Water Supply').innerText()))

// ---------------------------------------------------------------- departments CRUD
area = 'Departments'
await go('/departments/new')
await popup('save empty form → validation popup', 'error', /Please fix|required/, () => main().getByRole('button', { name: 'Save department' }).click())
await field('code').fill('demo-security'); await field('name').fill('Dup'); await field('sortOrder').fill('1')
await popup('duplicate code → error popup', 'error', /already exists/, () => main().getByRole('button', { name: 'Save department' }).click())
await field('code').fill('NEW-DEPT'); await field('name').fill('Landscaping'); await field('sortOrder').fill('20')
await popup('create → success popup', 'success', /Department created successfully/, () => main().getByRole('button', { name: 'Save department' }).click())
await settle(); await main().getByLabel('Search departments').fill('Landscaping'); await settle(700)
await popup('edit → success popup', 'success', /Department updated successfully/, async () => {
  await row('Landscaping').getByRole('link', { name: 'Edit' }).click(); await settle()
  await field('name').fill('Landscaping & Gardens'); await main().getByRole('button', { name: 'Save department' }).click()
})
await settle(); await main().getByLabel('Search departments').fill('Landscaping'); await settle(700)
await popup('deactivate → confirm popup', 'confirm', /Deactivate department\?/, () => row('Landscaping').getByRole('button', { name: 'Deactivate' }).click())
await popup('confirm → success popup', 'success', /Department deactivated successfully/, () => page.getByRole('alertdialog').getByRole('button', { name: 'Deactivate' }).click())
await main().getByLabel('Show inactive').check(); await settle()
await popup('reactivate → success popup', 'success', /Department reactivated successfully/, () => row('Landscaping').getByRole('button', { name: 'Reactivate' }).click())
await popup('confirm can be cancelled', 'confirm', /Deactivate department\?/, () => row('Landscaping').getByRole('button', { name: 'Deactivate' }).click())
await page.getByRole('alertdialog').getByRole('button', { name: 'Cancel' }).click(); await page.waitForTimeout(200)
record('Cancel keeps the record active', /Active/.test(await row('Landscaping').innerText()))

// ---------------------------------------------------------------- lookups
area = 'Lookups'
await go('/lookup-types/new')
await field('code').fill('PARKING_SLOT'); await field('name').fill('Parking Slot')
await popup('create type → success popup', 'success', /Lookup type created successfully/, () => main().getByRole('button', { name: 'Save lookup type' }).click())
await settle()
await main().getByRole('link', { name: 'New value' }).click(); await settle()
await field('code').fill('COVERED'); await field('label').fill('Covered'); await field('sortOrder').fill('1')
await popup('create value → success popup', 'success', /Lookup value created successfully/, () => main().getByRole('button', { name: 'Save lookup value' }).click())
await settle()
await popup('deactivate value → success popup', 'success', /Lookup value deactivated successfully/, async () => {
  await row('Covered').getByRole('button', { name: 'Deactivate' }).click(); await page.getByRole('alertdialog').getByRole('button', { name: 'Deactivate' }).click()
})
await go(`/lookup-types/${api.db.lookupTypes[0].id}/values`)
const typeSelect = main().locator('select').first()
await typeSelect.selectOption({ label: 'Occupancy Status (OCCUPANCY_STATUS)' }); await settle()
record('lookup type switcher changes the list', /Under Maintenance/.test(await main().innerText()))

// ---------------------------------------------------------------- organizations / communities
area = 'Organizations & Communities'
await go('/organizations/new')
await field('code').fill('NEW-ORG'); await field('name').fill('Green Valley Homes')
await popup('create organization → success popup', 'success', /Organization created successfully/, () => main().getByRole('button', { name: 'Save organization' }).click())
await go('/communities/new')
await field('code').fill('NEW-COM'); await field('name').fill('Green Valley Phase 1')
await popup('save without organization → error popup', 'error', /Select an organization/, () => main().getByRole('button', { name: 'Save community' }).click())
await popup('create community → success popup', 'success', /Community created successfully/, async () => {
  await pick(main().getByPlaceholder('Search organizations'), 'Green Valley'); await main().getByRole('button', { name: 'Save community' }).click()
})
await settle()
await main().getByRole('link', { name: 'Edit' }).last().click(); await settle(700)
const orgShown = await main().locator('form [role=combobox]').first().inputValue()
record('community edit shows its organization name', orgShown.length > 0, `"${orgShown}"`)

// ---------------------------------------------------------------- roles / users
area = 'Roles & Users'
await go('/roles/new')
await field('name').fill('Facility Supervisor')
await popup('create role → success popup', 'success', /Role created successfully/, () => main().getByRole('button', { name: 'Save role' }).click())
await settle()
await popup('assign permission → success popup', 'success', /Permission assigned successfully/, () => pick(main().getByPlaceholder('Search active permissions'), 'View Buildings'))
await settle()
await popup('remove permission → confirm + success', 'success', /Permission removed successfully/, async () => {
  await main().locator('div.rounded-lg', { hasText: 'View Buildings' }).getByRole('button', { name: 'Remove' }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Remove permission' }).click()
})
await go('/users/new')
await field('email').fill('new.staff@demo.local'); await field('password').fill('Demo@12345'); await field('confirmPassword').fill('Other@12345')
await popup('password mismatch → error popup', 'error', /do not match/, () => main().getByRole('button', { name: 'Create user' }).click())
await field('confirmPassword').fill('Demo@12345')
await popup('create user → success popup', 'success', /User created successfully/, () => main().getByRole('button', { name: 'Create user' }).click())
await settle()
await popup('assign role → success popup', 'success', /Role assigned successfully/, () => pick(main().getByPlaceholder('Search active roles'), 'Security Guard'))
await settle()
await popup('deactivate user → confirm + success', 'success', /User deactivated successfully/, async () => {
  await main().getByRole('button', { name: 'Deactivate' }).click(); await page.getByRole('alertdialog').getByRole('button', { name: 'Deactivate' }).click()
})

// ---------------------------------------------------------------- memberships
area = 'Memberships'
await go('/memberships')
await pick(main().getByPlaceholder('Search organizations'), 'Sunrise'); await settle()
record('members table shows emails and role names', /admin@dwar\.local[\s\S]*Admin/.test(await main().innerText()))
await popup('save without user → error popup', 'error', /Select/, () => main().getByRole('button', { name: 'Save', exact: true }).click())
await popup('invite → success popup + token', 'success', /Invitation created/, async () => {
  await main().getByRole('button', { name: 'Invitation' }).click()
  await main().locator('input[name=email]').fill('guest.owner@demo.local')
  await pick(main().getByPlaceholder('Search active roles'), 'Resident', /^Resident$/)
  await main().getByRole('button', { name: 'Save', exact: true }).click()
})
record('token shown with copy button', await main().getByRole('button', { name: 'Copy token' }).isVisible())
const invRow = main().locator('tbody tr', { hasText: 'guest.owner@demo.local' })
await popup('new link → success popup', 'success', /New invitation link created/, () => invRow.getByRole('button', { name: 'New link' }).click())
await popup('revoke → confirm + success', 'success', /Invitation revoked/, async () => { await invRow.getByRole('button', { name: 'Revoke' }).click(); await page.getByRole('alertdialog').getByRole('button', { name: 'Revoke' }).click() })
await popup('change own status → refused (error popup)', 'error', /cannot remove your own/, () =>
  main().locator('tbody tr', { hasText: 'admin@dwar.local' }).locator('select').selectOption({ label: 'Suspended' }))

// ---------------------------------------------------------------- buildings / units
area = 'Buildings & Units'
await go('/buildings/new')
await field('code').fill('DEMO-TD'); await field('name').fill('Tower D')
await popup('create building → success popup', 'success', /Building created successfully/, () => main().getByRole('button', { name: 'Save building' }).click())
await settle()
record('new building appears in list immediately', await row('Tower D').isVisible())
await go('/units/new')
await field('unitNumber').fill('D-101')
await popup('save without type/occupancy → error popup', 'error', /Select Unit type and Occupancy status/, () => main().getByRole('button', { name: 'Save unit' }).click())
await popup('create unit → success popup', 'success', /Unit created successfully/, async () => {
  const c = main().locator('form [role=combobox]')
  await pick(c.nth(0), 'Tower D'); await pick(c.nth(1), 'Apartment'); await pick(c.nth(2), 'Vacant')
  await main().getByRole('button', { name: 'Save unit' }).click()
})
await settle(); await main().getByLabel('Search unit number').fill('D-101'); await settle(700)
await row('D-101').getByRole('link', { name: 'Edit' }).click(); await settle(900)
const unitCombos = await main().locator('form [role=combobox]').evaluateAll((e) => e.map((x) => x.value))
record('unit edit shows building, type, occupancy', unitCombos.join('|') === 'Tower D|Apartment|Vacant', unitCombos.join(' | '))

// ---------------------------------------------------------------- residents
area = 'Residents'
await go('/residents/new')
await field('firstName').fill('Meera'); await field('lastName').fill('Kulkarni'); await field('phone').fill('12345')
await popup('invalid phone → validation popup', 'error', /Phone/, () => main().getByRole('button', { name: 'Register resident' }).click())
await field('phone').fill('+919812345678')
await popup('missing resident type → error popup', 'error', /Select a resident type/, () => main().getByRole('button', { name: 'Register resident' }).click())
await popup('register → success popup', 'success', /Resident registered successfully/, async () => {
  await pick(main().locator('form [role=combobox]').last(), 'Owner', /^Owner$/); await main().getByRole('button', { name: 'Register resident' }).click()
})
await settle()
record('list shows Pending badge for new resident', /Meera Kulkarni[\s\S]*Pending/.test(await row('Meera').innerText()))
await row('Meera').getByRole('link', { name: 'View' }).click(); await settle(700)
await popup('approve → success popup', 'success', /Resident approved/, () => main().getByRole('button', { name: 'Approve' }).click())
await settle()
await popup('assign unit → success popup', 'success', /Unit assigned/, async () => {
  await pick(main().getByPlaceholder('Search unit'), 'D-101'); await pick(main().getByPlaceholder('Relationship'), 'Owner', /^Owner$/)
  await main().getByRole('button', { name: 'Assign unit' }).click()
})
await settle()
record('assignment shows unit number', /Unit D-101/.test(await main().innerText()))
await popup('remove unit → confirm + success', 'success', /Unit assignment removed/, async () => {
  await main().locator('div.rounded-lg', { hasText: 'Unit D-101' }).getByRole('button', { name: 'Remove' }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Remove' }).click()
})
await popup('deactivate resident → confirm + success', 'success', /Resident deactivated/, async () => {
  await main().getByRole('button', { name: 'Deactivate' }).click(); await page.getByRole('alertdialog').getByRole('button', { name: 'Deactivate' }).click()
})
await settle()
await popup('reactivate resident → success popup', 'success', /Resident reactivated/, () => main().getByRole('button', { name: 'Reactivate' }).click())
await go('/activity-log')
const before = await main().locator('tbody tr').count()
await main().locator('select').selectOption({ label: 'Resident registration approved' }); await settle()
record('activity log filter narrows the list', (await main().locator('tbody tr').count()) < before)

// ---------------------------------------------------------------- profile, forbidden, sign out
area = 'Profile & session'
await go('/profile')
await popup('change language → popup in Marathi', 'success', /भाषा बदलली/, () => main().locator('select').selectOption('mr'))
record('page re-renders in Marathi', /माझे प्रोफाइल/.test(await main().innerText()))
await main().locator('select').selectOption('en'); await page.getByRole('dialog').getByRole('button').click().catch(() => {})
await page.evaluate(() => {
  const s = JSON.parse(localStorage.getItem('dwar-auth')); s.state.currentUser.permissions = ['ORGANIZATIONS_VIEW']; localStorage.setItem('dwar-auth', JSON.stringify(s))
})
await popup('no-permission page → error popup', 'error', /do not have permission to open that page/, () => go('/departments'))
await popup('sign out → popup on login page', 'success', /signed out/, async () => { await page.locator('aside').getByRole('button', { name: 'Sign out' }).first().click(); await page.waitForURL('**/login') })
await go('/users')
record('protected page redirects to login after sign out', page.url().includes('/login'))

await ctx.close()
await browser.close()

// =====================================================================================================
// report
// =====================================================================================================
const counts = { PASS: 0, WARN: 0, FAIL: 0 }
results.forEach((r) => counts[r.ok]++)
const axeRows = Object.entries(axeSummary).map(([id, v]) => ({ id, impact: v.impact, help: v.help, pages: [...v.pages], sample: v.sample }))
fs.writeFileSync(OUT + 'results.json', JSON.stringify({ counts, results, axe: axeRows }, null, 2))
console.log(`\n${counts.PASS} passed, ${counts.WARN} warnings, ${counts.FAIL} failed`)
console.log('\nAccessibility issues by rule:')
for (const a of axeRows) console.log(`  ${a.impact.padEnd(8)} ${a.id} — ${a.help} — ${a.pages.length} pages (e.g. ${a.sample})`)
