// Checks that the side menu scrolls when it is taller than the window (desktop sidebar and phone drawer).
import { chromium } from 'playwright'
import fs from 'node:fs'
import { createMockApi } from './mock-api.mjs'

const BASE = 'http://localhost:5173'
const OUT = new URL('./out/sidebar/', import.meta.url).pathname.replace(/^\/(\w:)/, '$1')
fs.mkdirSync(OUT, { recursive: true })
let pass = 0, fail = 0
const check = (n, ok, d = '') => { ok ? pass++ : fail++; console.log(`${ok ? 'PASS' : 'FAIL'} ${n}${d ? ' — ' + d : ''}`) }

const browser = await chromium.launch()
for (const [w, h, label] of [[1440, 700, 'desktop 1440x700'], [1280, 600, 'desktop 1280x600'], [390, 640, 'phone 390x640']]) {
  const api = createMockApi()
  const ctx = await browser.newContext({ viewport: { width: w, height: h } })
  const page = await ctx.newPage()
  await page.route('http://localhost:5211/**', (r) => api.route(r))
  await page.goto(BASE + '/login')
  await page.evaluate(([codes, ORG, H]) => {
    localStorage.setItem('dwar.language', 'en')
    localStorage.setItem('dwar-auth', JSON.stringify({ state: { token: 'm', expiresAt: new Date(Date.now() + 36e5).toISOString(), currentUser: { id: 'u', email: 'admin@dwar.local', roles: ['Admin'], permissions: codes } }, version: 0 }))
    localStorage.setItem('dwar-tenant-context', JSON.stringify({ state: { organizationId: ORG, communityId: H }, version: 0 }))
  }, [api.db.permissions.map((p) => p.code), api.ids.ORG, api.ids.H])
  await page.goto(BASE + '/units')
  await page.waitForLoadState('networkidle')
  if (w < 1024) { await page.getByRole('button', { name: 'Open side menu' }).click(); await page.waitForTimeout(300) }
  const nav = page.locator('nav.sidebar-scroll:visible')
  const m = await nav.evaluate((e) => ({ scrollH: e.scrollHeight, clientH: e.clientHeight, overflowY: getComputedStyle(e).overflowY }))
  check(`${label}: menu is scrollable when taller than the window`, m.scrollH > m.clientH && m.overflowY === 'auto', `content ${m.scrollH}px in ${m.clientH}px`)
  const signOut = page.locator('aside:visible').getByRole('button', { name: 'Sign out' })
  const so = await signOut.boundingBox()
  check(`${label}: account + Sign out stay visible at the bottom`, !!so && so.y + so.height <= h, so ? `bottom at ${Math.round(so.y + so.height)} / ${h}` : 'not visible')
  await page.screenshot({ path: `${OUT}${label.replace(/\W+/g, '_')}-top.png` })
  await nav.hover()
  await page.mouse.wheel(0, 2000)
  await page.waitForTimeout(300)
  const last = nav.getByRole('link', { name: 'Lookup Management' })
  const lb = await last.boundingBox()
  check(`${label}: mouse wheel reaches the last item`, !!lb && lb.y >= 0 && lb.y + lb.height <= h, lb ? `Lookup Management at y=${Math.round(lb.y)}` : '')
  await page.screenshot({ path: `${OUT}${label.replace(/\W+/g, '_')}-scrolled.png` })
  await last.click()
  await page.waitForURL('**/lookup-types')
  check(`${label}: last item can be clicked`, page.url().endsWith('/lookup-types'))
  if (w < 1024) { await page.getByRole('button', { name: 'Open side menu' }).click(); await page.waitForTimeout(300) }
  await page.reload(); await page.waitForLoadState('networkidle')
  if (w < 1024) { await page.getByRole('button', { name: 'Open side menu' }).click(); await page.waitForTimeout(300) }
  const active = await page.locator('nav.sidebar-scroll:visible a[aria-current="page"]').boundingBox()
  check(`${label}: current page's item is scrolled into view after reload`, !!active && active.y >= 0 && active.y + active.height <= h, active ? `y=${Math.round(active.y)}` : '')
  const pageOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1)
  check(`${label}: no horizontal page scroll`, !pageOverflow)
  await ctx.close()
}
await browser.close()
console.log(`\n${pass}/${pass + fail} passed`)
