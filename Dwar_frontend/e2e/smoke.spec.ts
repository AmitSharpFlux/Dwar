import { expect, test } from '@playwright/test'
import { login, main } from './helpers'

test.describe('smoke (read-only)', () => {
  test('wrong password shows an error', async ({ page }) => {
    await page.goto('/login')
    await page.locator('input[type=email]').fill(process.env.E2E_EMAIL ?? 'nobody@example.com')
    await page.locator('input[type=password]').fill('definitely-wrong')
    await page.getByRole('button', { name: 'Sign in' }).click()
    await expect(page.getByRole('alert').first()).toBeVisible()
    await expect(page).toHaveURL(/\/login/)
  })

  test('every menu page loads without errors', async ({ page }) => {
    const errors: string[] = []
    page.on('pageerror', (e) => errors.push(String(e)))
    page.on('response', (r) => {
      if (r.url().includes('/api/') && r.status() >= 500) errors.push(`${r.status()} ${r.url()}`)
    })
    await login(page)
    const links = await page.locator('nav[aria-label="Administration menu"] a').all()
    const targets = await Promise.all(links.map(async (l) => ({ name: (await l.innerText()).trim(), href: await l.getAttribute('href') })))
    expect(targets.length).toBeGreaterThan(3)
    for (const target of targets) {
      await page.goto(target.href!)
      await expect(page, target.name).not.toHaveURL(/forbidden/)
      await expect(main(page)).not.toBeEmpty()
    }
    expect(errors).toEqual([])
  })

  test('sign out protects routes again', async ({ page }) => {
    await login(page)
    await page.locator('aside').getByRole('button', { name: 'Sign out' }).first().click()
    await expect(page).toHaveURL(/\/login/)
    await page.goto('/users')
    await expect(page).toHaveURL(/\/login/)
  })
})
