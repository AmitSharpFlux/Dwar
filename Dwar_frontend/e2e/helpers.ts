import { expect, type Locator, type Page } from '@playwright/test'

export const writesAllowed = process.env.E2E_ALLOW_WRITES === '1'
export const suffix = Date.now().toString(36).toUpperCase().slice(-5)

export function credentials() {
  const email = process.env.E2E_EMAIL
  const password = process.env.E2E_PASSWORD
  if (!email || !password) throw new Error('Set E2E_EMAIL and E2E_PASSWORD to run the end-to-end tests.')
  return { email, password }
}

export async function login(page: Page) {
  const { email, password } = credentials()
  await page.goto('/login')
  await page.locator('input[type=email]').fill(email)
  await page.locator('input[type=password]').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).not.toHaveURL(/\/login/)
}

export const main = (page: Page) => page.locator('main')
export const row = (page: Page, text: string) => main(page).locator('tbody tr', { hasText: text }).first()
export const toast = (page: Page) => page.locator('[aria-live="polite"]')

/** Types into a SearchableDropdown and picks the first option containing `optionText`. */
export async function pick(page: Page, combo: Locator, search: string, optionText: string | RegExp = search) {
  await combo.click()
  await combo.fill(search)
  const listId = await combo.getAttribute('aria-controls')
  await page.locator(`[id="${listId}"] [role=option]`, { hasText: optionText }).first().locator('button').click()
}

export async function confirmDialog(page: Page, button: string | RegExp) {
  await page.getByRole('dialog').getByRole('button', { name: button }).click()
}
