// Live UI test of the Gate desk and Gate records pages (real backend through the gateway, real logins).
import { chromium } from 'playwright'
import AxeBuilder from '@axe-core/playwright'
import fs from 'node:fs'

const BASE = 'http://localhost:5173'
const G = 'http://localhost:5211'
const OUT = new URL('./out/gate/', import.meta.url).pathname.replace(/^\/(\w:)/, '$1')
fs.mkdirSync(OUT, { recursive: true })
let pass = 0, fail = 0
const check = (n, ok, d = '') => { ok ? pass++ : fail++; console.log(`${ok ? 'PASS' : 'FAIL'} ${n}${d ? ' — ' + d : ''}`) }

async function api(token, method, path, body) {
  const r = await fetch(G + path, { method, headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) }, body: body === undefined ? undefined : JSON.stringify(body) })
  const j = await r.json().catch(() => null)
  return { status: r.status, data: j?.data }
}
const token = async (email, password = 'Demo@12345') => (await api(null, 'POST', '/api/identity/auth/login', { email, password })).data.token
const guardT = await token('guard.heights@demo.local')
const priyaT = await token('priya.sharma@demo.local')
const nehaT = await token('neha.sharma@demo.local')
const S = (await api(guardT, 'GET', '/api/resident/gate/my-communities')).data[0]
const scope = { organizationId: S.organizationId, communityId: S.communityId }
const a101 = (await api(priyaT, 'GET', '/api/resident/me/gate/units')).data[0]

const closePopup = async (page) => {
  const ok = page.getByRole('button', { name: 'OK' })
  if (await ok.isVisible().catch(() => false)) await ok.click()
}
const browser = await chromium.launch()
async function signIn(email, password, lang = 'en') {
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 1000 } })
  const page = await ctx.newPage()
  const errors = []
  page.on('pageerror', (e) => errors.push(e.message))
  await page.goto(BASE + '/login')
  await page.evaluate(([l, s]) => {
    localStorage.setItem('dwar.language', l)
    localStorage.setItem('dwar-tenant-context', JSON.stringify({ state: s, version: 0 }))
  }, [lang, scope])
  await page.reload()
  await page.locator('input[type=email], input[name=email]').first().fill(email)
  await page.locator('input[type=password]').first().fill(password)
  await page.locator('form button[type=submit]').click()
  await page.waitForURL((u) => !u.pathname.startsWith('/login'), { timeout: 15000 })
  await page.locator('nav.sidebar-scroll a').first().waitFor()
  await closePopup(page)
  return { ctx, page, errors }
}
const _unused = 0
const popupText = async (page) => (await page.locator('[role=dialog],[role=alertdialog]').first().innerText().catch(() => '')).replace(/\s+/g, ' ')

// ---------------- guard
{
  const { ctx, page, errors } = await signIn('guard.heights@demo.local', 'Demo@12345')
  await page.locator('nav.sidebar-scroll a').first().waitFor()
  const nav = (await page.locator('nav.sidebar-scroll a').allInnerTexts()).map((x) => x.trim())
  check('guard menu shows Gate desk but not Gate records', nav.includes('Gate desk') && !nav.includes('Gate records'), nav.join(', '))
  await page.goto(BASE + '/gate')
  await page.getByRole('heading', { name: 'Gate desk' }).waitFor()
  await page.waitForLoadState('networkidle')
  await page.screenshot({ path: OUT + '1-guard-desk.png', fullPage: true })
  check('header title is Gate desk', (await page.locator('header').innerText()).includes('Gate desk'))

  // walk-in through the form
  const walkForm = page.locator('form', { hasText: 'New visitor' })
  await walkForm.getByRole('combobox', { name: 'Search flat' }).click()
  await walkForm.getByRole('combobox', { name: 'Search flat' }).fill('A-101')
  await walkForm.getByRole('listbox').getByRole('option', { name: /A-101/ }).first().click()
  await walkForm.locator('select').selectOption('DELIVERY')
  await page.getByLabel('Visitor name').fill('UI test courier')
  await page.getByLabel('Company (optional)').fill('Swift Parcels')
  await page.getByRole('button', { name: 'Ask resident' }).click()
  await page.waitForTimeout(1200)
  const walkPopup = await popupText(page)
  check('walk-in shows a success popup', walkPopup.includes('Visitor recorded'), walkPopup)
  await closePopup(page)
  await page.waitForTimeout(800)
  const row = page.locator('tbody tr', { hasText: 'UI test courier' }).first()
  check('new visitor appears as waiting for the resident', (await row.innerText()).includes('Waiting for resident'))

  // resident approves from the API; the guard's page refreshes itself
  const visitId = (await api(priyaT, 'GET', '/api/resident/me/gate/visits?pendingOnly=true')).data.items.find((v) => v.visitorName === 'UI test courier').id
  await api(priyaT, 'POST', `/api/resident/me/gate/visits/${visitId}/approve`)
  await page.locator('tbody tr', { hasText: 'UI test courier' }).getByRole('button', { name: 'Let in' }).waitFor({ timeout: 15000 })
  check('approval reaches the gate without reloading', true)
  await page.locator('tbody tr', { hasText: 'UI test courier' }).getByRole('button', { name: 'Let in' }).click()
  await page.waitForTimeout(1000)
  check('let in shows a success popup', (await popupText(page)).includes('Visitor checked in'))
  await closePopup(page)
  await page.locator('tbody tr', { hasText: 'UI test courier' }).getByRole('button', { name: 'Check out' }).click()
  await page.waitForTimeout(1000)
  await closePopup(page)

  // pre-approval code
  const now = Date.now()
  const passRes = await api(priyaT, 'POST', '/api/resident/me/gate/passes', { unitId: a101.unitId, visitorType: 'GUEST', visitorName: 'UI test guest', validFrom: new Date(now - 60e3).toISOString(), validUntil: new Date(now + 3600e3).toISOString(), maxEntries: 1 })
  await page.getByLabel('6-digit code').fill(passRes.data.code)
  await page.getByRole('button', { name: 'Check code' }).click()
  await page.getByText('Pre-approved visitor').waitFor()
  await page.screenshot({ path: OUT + '2-guard-code.png' })
  await page.getByRole('button', { name: 'Let in' }).first().click()
  await page.waitForTimeout(1000)
  check('pre-approved guest let in from the code panel', (await popupText(page)).includes('Visitor checked in'))
  await closePopup(page)

  // wrong code
  await page.getByLabel('6-digit code').fill('000001')
  await page.getByRole('button', { name: 'Check code' }).click()
  await page.waitForTimeout(1000)
  const wrong = await popupText(page)
  check('unknown code shows an error popup', wrong.includes('No pass, daily help or parcel has this code'), wrong)
  await closePopup(page)

  // SOS banner
  const sos = await api(nehaT, 'POST', '/api/resident/me/gate/alerts', { alertType: 'SECURITY', message: 'UI test: stranger in the lobby' })
  await page.getByRole('alert').filter({ hasText: 'UI test: stranger in the lobby' }).waitFor({ timeout: 15000 })
  await page.screenshot({ path: OUT + '3-guard-sos.png' })
  check('emergency alert appears on the gate desk by itself', true)
  await page.getByRole('button', { name: 'Acknowledge' }).first().click()
  await page.waitForTimeout(800)
  await closePopup(page)
  await page.getByRole('button', { name: 'Resolve' }).first().click()
  await page.waitForTimeout(800)
  await closePopup(page)
  const alertState = (await api(guardT, 'GET', `/api/resident/gate/alerts?organizationId=${scope.organizationId}&communityId=${scope.communityId}`)).data.items.some((a) => a.id === sos.data.id)
  check('alert acknowledged and resolved from the page', !alertState)

  const axe = await new AxeBuilder({ page }).include('main').analyze()
  check('gate desk has no accessibility violations', axe.violations.length === 0, axe.violations.map((v) => `${v.id}(${v.nodes.length})`).join(', '))
  const records = await page.goto(BASE + '/gate-records')
  await page.waitForTimeout(800)
  check('guard cannot open Gate records', page.url().includes('forbidden') || (await page.locator('main').innerText()).match(/403|permission/i) !== null, page.url())
  check('no script errors (guard)', errors.length === 0, errors.join(' | '))
  void records
  await ctx.close()
}

// ---------------- manager
{
  const { ctx, page, errors } = await signIn('manager@demo.local', 'Demo@12345')
  await page.goto(BASE + '/gate-records')
  await page.getByRole('heading', { name: 'Gate records' }).waitFor()
  await page.waitForLoadState('networkidle')
  check('visitor log lists today’s visitors', (await page.locator('tbody tr').count()) >= 3)
  await page.screenshot({ path: OUT + '4-records-visitors.png', fullPage: true })
  await page.getByLabel('Search visitors').fill('UI test courier')
  await page.waitForTimeout(1200)
  check('search filters the log', (await page.locator('tbody tr').count()) >= 1 && (await page.locator('tbody').innerText()).includes('UI test courier'))
  for (const tab of ['Pre-approvals', 'Daily help', 'Attendance', 'Vehicles', 'Alerts']) {
    await page.getByRole('tab', { name: tab }).click()
    await page.waitForLoadState('networkidle')
    await page.waitForTimeout(300)
    await page.screenshot({ path: OUT + `5-records-${tab.toLowerCase().replace(/\W+/g, '-')}.png`, fullPage: true })
    const axe = await new AxeBuilder({ page }).include('main').analyze()
    check(`${tab} tab loads without accessibility violations`, axe.violations.length === 0, axe.violations.map((v) => `${v.id}(${v.nodes.length})`).join(', '))
  }
  // add daily help through the form
  await page.getByRole('tab', { name: 'Daily help' }).click()
  await page.getByRole('button', { name: 'Add daily help' }).click()
  await page.locator('form', { hasText: 'Works for flats' }).getByLabel('Name').fill('UI test driver')
  await page.locator('form', { hasText: 'Works for flats' }).locator('select').selectOption('DRIVER')
  const helpForm = page.locator('form', { hasText: 'Works for flats' })
  await helpForm.getByRole('combobox', { name: 'Search flat' }).click()
  await helpForm.getByRole('combobox', { name: 'Search flat' }).fill('A-102')
  await helpForm.getByRole('listbox').getByRole('option', { name: /A-102/ }).first().click()
  await page.keyboard.press('Escape')
  await page.locator('form', { hasText: 'Works for flats' }).getByRole('button', { name: 'Save' }).click()
  await page.waitForTimeout(1200)
  check('manager registers daily help with a success popup', (await popupText(page)).includes('Daily help registered'))
  await closePopup(page)
  await page.getByLabel('Search daily help').fill('UI test driver')
  await page.waitForTimeout(1200)
  const helperRow = await page.locator('tbody tr', { hasText: 'UI test driver' }).first().innerText()
  check('new helper is listed with a passcode and flat', /\d{6}/.test(helperRow) && helperRow.includes('A-102'), helperRow.replace(/\s+/g, ' '))
  check('no script errors (manager)', errors.length === 0, errors.join(' | '))
  await ctx.close()
}

// ---------------- Marathi
{
  const { ctx, page } = await signIn('manager@demo.local', 'Demo@12345', 'mr')
  await page.goto(BASE + '/gate-records')
  await page.waitForLoadState('networkidle')
  const text = await page.locator('main').innerText()
  check('Gate records page is in Marathi', text.includes('गेट नोंदी') && text.includes('अभ्यागत'))
  await page.screenshot({ path: OUT + '6-records-marathi.png' })
  await ctx.close()
}
await browser.close()
console.log(`\n${pass}/${pass + fail} passed`)
process.exit(fail ? 1 : 0)
