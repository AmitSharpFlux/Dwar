// Logs into the admin web app as every demo account and checks what each role sees. Read-only.
import { chromium } from 'playwright'
import fs from 'node:fs'

const BASE = 'http://localhost:5173'
const OUT = new URL('./out/demo/', import.meta.url).pathname.replace(/^\/(\w:)/, '$1')
fs.mkdirSync(OUT, { recursive: true })
const results = []
const check = (who, name, ok, detail = '') => {
  results.push({ who, name, ok: !!ok, detail })
  console.log(`${ok ? 'PASS' : 'FAIL'} [${who}] ${name}${detail ? ' — ' + detail : ''}`)
}

const browser = await chromium.launch()
async function session(email, password = 'Demo@12345') {
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } })
  const page = await ctx.newPage()
  page.setDefaultTimeout(10000)
  const errors = []
  page.on('pageerror', (e) => errors.push(String(e).slice(0, 150)))
  page.on('response', (r) => { if (r.url().includes(':5211') && r.status() >= 500) errors.push(`${r.status()} ${r.url().replace('http://localhost:5211', '')}`) })
  await page.goto(BASE + '/login')
  await page.locator('input[type=email]').fill(email)
  await page.locator('input[type=password]').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.waitForURL((u) => !u.pathname.includes('/login'), { timeout: 15000 }).catch(() => {})
  await page.waitForLoadState('networkidle').catch(() => {})
  return { ctx, page, errors }
}
const nav = (page) => page.locator('nav[aria-label="Administration menu"] a').allInnerTexts()
const shot = (page, name) => page.screenshot({ path: `${OUT}${name}.png`, fullPage: true })
async function pick(page, combo, text) {
  await combo.click()
  await combo.fill(text)
  const id = await combo.getAttribute('aria-controls')
  await page.locator(`[id="${id}"] [role=option]`, { hasText: text }).first().locator('button').click()
  await page.waitForLoadState('networkidle').catch(() => {})
}
async function chooseContext(page, community) {
  const combos = page.locator('header [aria-label="Tenant context"] [role=combobox]')
  await pick(page, combos.nth(0), 'Sunrise Residency Group')
  await pick(page, combos.nth(1), community)
}
const settle = async (page) => { await page.waitForLoadState('networkidle').catch(() => {}); await page.waitForTimeout(600) }
const mainText = async (page) => (await page.locator('main').innerText()).replace(/\s+/g, ' ')

// ---------------------------------------------------------------- admin
{
  const who = 'admin@dwar.local'
  const { ctx, page, errors } = await session(who, 'Admin@12345')
  check(who, 'lands on dashboard', new URL(page.url()).pathname === '/', page.url())
  await chooseContext(page, 'Sunrise Heights')
  await settle(page)
  check(who, 'dashboard shows demo organization', (await page.locator('main h1').innerText()).includes('Sunrise Residency Group'), await mainText(page))
  await shot(page, '01-admin-dashboard')
  for (const [path, file, expectText] of [
    ['/buildings', '02-admin-buildings', 'Tower A'],
    ['/units', '03-admin-units', 'A-101'],
    ['/residents', '04-admin-residents', 'Priya Sharma'],
    ['/resident-reports', '05-admin-reports', 'Units'],
    ['/activity-log', '06-admin-activity-log', 'Resident registration approved'],
    ['/memberships', '07-admin-memberships', 'Memberships'],
  ]) {
    await page.goto(BASE + path); await settle(page)
    if (path === '/memberships') { await pick(page, page.locator('main').getByPlaceholder('Search organizations'), 'Sunrise Residency Group'); await settle(page) }
    const text = await mainText(page)
    check(who, `${path} shows demo data`, text.includes(expectText), text.slice(0, 160))
    await shot(page, file)
  }
  const memberText = await mainText(page)
  check(who, 'memberships show emails and role names, invitation listed', memberText.includes('manager@demo.local') && memberText.includes('Security Guard') && memberText.includes('new.owner@demo.local'), '')
  await page.goto(BASE + '/users'); await settle(page)
  check(who, 'users list contains demo users', (await mainText(page)).includes('guard.heights@demo.local'))
  await shot(page, '08-admin-users')
  check(who, 'no server/page errors', errors.length === 0, errors.join('; '))
  await ctx.close()
}

// ---------------------------------------------------------------- manager
{
  const who = 'manager@demo.local'
  const { ctx, page, errors } = await session(who)
  const menu = await nav(page)
  check(who, 'menu', menu.includes('Buildings') && menu.includes('Residents') && menu.includes('Activity Log') && !menu.includes('Departments') && !menu.includes('Users') && !menu.includes('Roles'), menu.join(', '))
  await chooseContext(page, 'Sunrise Heights'); await settle(page)
  await page.goto(BASE + '/residents'); await settle(page)
  check(who, 'can register residents', await page.getByRole('link', { name: 'Register resident' }).isVisible())
  check(who, 'sees contact details', (await mainText(page)).includes('@demo.local'))
  await page.locator('main tbody tr', { hasText: 'Vikram Singh' }).getByRole('link', { name: 'View' }).click(); await settle(page)
  const t = await mainText(page)
  check(who, 'pending resident shows Approve / Reject', t.includes('PENDING') && (await page.getByRole('button', { name: 'Approve' }).isVisible()) && (await page.getByRole('button', { name: 'Reject' }).isVisible()))
  await shot(page, '09-manager-pending-resident')
  await page.goto(BASE + '/residents'); await settle(page)
  await page.locator('main tbody tr', { hasText: 'Priya Sharma' }).getByRole('link', { name: 'View' }).click(); await settle(page)
  check(who, 'approved resident shows assigned flat by number', (await mainText(page)).includes('Unit A-101'), (await mainText(page)).match(/Unit assignments.{0,80}/)?.[0])
  await shot(page, '10-manager-resident-priya')
  await page.goto(BASE + '/buildings'); await settle(page)
  check(who, 'can add buildings', await page.getByRole('link', { name: 'New building' }).isVisible())
  await page.goto(BASE + '/units'); await settle(page)
  await page.locator('main tbody tr', { hasText: 'A-102' }).getByRole('link', { name: 'Edit' }).click(); await settle(page); await page.waitForTimeout(1200)
  const combos = await page.locator('main form [role=combobox]').evaluateAll((e) => e.map((x) => x.value))
  check(who, 'unit edit shows building / type / occupancy names', combos.join('|') === 'Tower A|Apartment|Occupied', combos.join(' | '))
  await shot(page, '11-manager-unit-edit')
  await chooseContext(page, 'Sunrise Gardens'); await page.goto(BASE + '/residents'); await settle(page)
  check(who, 'switching to Gardens shows Gardens residents', (await mainText(page)).includes('Sunita Rao') && !(await mainText(page)).includes('Priya'))
  check(who, 'no server/page errors', errors.length === 0, errors.join('; '))
  await ctx.close()
}

// ---------------------------------------------------------------- guards
for (const [who, community, mine, other] of [
  ['guard.heights@demo.local', 'Sunrise Heights', 'Priya Sharma', 'Sunrise Gardens'],
  ['guard.gardens@demo.local', 'Sunrise Gardens', 'Sunita Rao', 'Sunrise Heights'],
]) {
  const { ctx, page, errors } = await session(who)
  const menu = await nav(page)
  check(who, 'menu is view-only areas', !menu.includes('Users') && !menu.includes('Resident Reports') && menu.includes('Residents'), menu.join(', '))
  await chooseContext(page, community); await settle(page)
  // only the guard's own community should be offered
  const combo = page.locator('header [aria-label="Tenant context"] [role=combobox]').nth(1)
  await combo.click(); await combo.fill(''); await page.waitForTimeout(1200)
  const offered = await page.locator(`[id="${await combo.getAttribute('aria-controls')}"] [role=option]`).allInnerTexts()
  await page.keyboard.press('Escape')
  check(who, 'community selector offers only own community', offered.length === 1 && offered[0].includes(community), offered.join(', '))
  await page.goto(BASE + '/residents'); await settle(page)
  const text = await mainText(page)
  check(who, `sees ${mine}, contacts restricted`, text.includes(mine) && text.includes('Restricted') && !text.includes('@demo.local'))
  check(who, 'no Register button', !(await page.getByRole('link', { name: 'Register resident' }).isVisible()))
  await shot(page, `12-${who.split('@')[0]}-residents`)
  await page.goto(BASE + '/buildings'); await settle(page)
  check(who, 'buildings read-only (no New / Edit / Deactivate)', !(await page.getByRole('link', { name: 'New building' }).isVisible()) && (await page.locator('main tbody button, main tbody a').count()) === 0)
  await page.goto(BASE + '/resident-reports'); await settle(page)
  check(who, 'reports page is forbidden', page.url().includes('forbidden'))
  check(who, 'no server/page errors', errors.length === 0, errors.join('; '))
  await ctx.close()
}

// ---------------------------------------------------------------- residents in the admin web app
for (const who of ['priya.sharma@demo.local', 'kavya.nair@demo.local']) {
  const { ctx, page, errors } = await session(who)
  const menu = await nav(page)
  await shot(page, `13-${who.split('@')[0]}-web`)
  check(who, 'resident gets no admin data in the web panel', !menu.some((m) => ['Residents', 'Buildings', 'Users'].includes(m)), `menu: [${menu.join(', ')}], page: ${page.url().replace(BASE, '')} "${(await mainText(page)).slice(0, 80)}"`)
  check(who, 'no server/page errors', errors.length === 0, errors.join('; '))
  await ctx.close()
}

await browser.close()
fs.writeFileSync(new URL('./scenarios-ui.json', import.meta.url), JSON.stringify(results, null, 2))
console.log(`\n${results.filter((r) => r.ok).length}/${results.length} passed`)
