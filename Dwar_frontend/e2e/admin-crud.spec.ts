import { expect, test } from '@playwright/test'
import { confirmDialog, login, main, pick, row, suffix, toast, writesAllowed } from './helpers'

test.describe('admin CRUD (writes data)', () => {
  test.skip(!writesAllowed, 'Set E2E_ALLOW_WRITES=1 to run tests that create data.')
  test.beforeEach(async ({ page }) => login(page))

  test('department: create, duplicate rejected, edit, deactivate, show inactive, reactivate', async ({ page }) => {
    const code = `E2E-${suffix}`
    await page.goto('/departments/new')
    await main(page).locator('[name=code]').fill(code)
    await main(page).locator('[name=name]').fill(`E2E Dept ${suffix}`)
    await main(page).locator('[name=sortOrder]').fill('1')
    await main(page).getByRole('button', { name: 'Save department' }).click()
    await expect(row(page, code)).toBeVisible()

    await page.goto('/departments/new')
    await main(page).locator('[name=code]').fill(code)
    await main(page).locator('[name=name]').fill('dup')
    await main(page).locator('[name=sortOrder]').fill('1')
    await main(page).getByRole('button', { name: 'Save department' }).click()
    await expect(toast(page)).toContainText(/already exists/i)

    await page.goto('/departments')
    await row(page, code).getByRole('link', { name: 'Edit' }).click()
    await main(page).locator('[name=name]').fill(`E2E Dept ${suffix} edited`)
    await main(page).getByRole('button', { name: 'Save department' }).click()
    await expect(row(page, `${suffix} edited`)).toBeVisible()

    await row(page, code).getByRole('button', { name: 'Deactivate' }).click()
    await confirmDialog(page, 'Deactivate')
    await expect(row(page, code)).toHaveCount(0)
    await main(page).getByLabel('Show inactive').check()
    await expect(row(page, code)).toContainText('Inactive')
    await row(page, code).getByRole('button', { name: 'Reactivate' }).click()
    await expect(row(page, code)).toContainText('Active')
    await row(page, code).getByRole('button', { name: 'Deactivate' }).click()
    await confirmDialog(page, 'Deactivate')
  })

  test('organization + community with tenant context and dashboard', async ({ page }) => {
    const org = `E2E Org ${suffix}`
    const com = `E2E Community ${suffix}`
    await page.goto('/organizations/new')
    await main(page).locator('[name=code]').fill(`E2E-O-${suffix}`)
    await main(page).locator('[name=name]').fill(org)
    await main(page).getByRole('button', { name: 'Save organization' }).click()
    await expect(row(page, org)).toBeVisible()

    await page.goto('/communities/new')
    await pick(page, main(page).getByPlaceholder('Search organizations'), org)
    await main(page).locator('[name=code]').fill(`E2E-C-${suffix}`)
    await main(page).locator('[name=name]').fill(com)
    await main(page).getByRole('button', { name: 'Save community' }).click()
    await expect(row(page, com)).toBeVisible()

    await page.goto('/')
    const context = page.locator('header [aria-label="Tenant context"] [role=combobox]')
    await pick(page, context.nth(0), org)
    await pick(page, context.nth(1), com)
    await expect(main(page).locator('h1')).toHaveText(org)
    // The header keeps showing the selected organization after navigating.
    await page.goto('/buildings')
    await expect(context.nth(0)).toHaveValue(org)

    for (const [path, text] of [
      ['/communities', com],
      ['/organizations', org],
    ] as const) {
      await page.goto(path)
      await row(page, text).getByRole('button', { name: 'Deactivate' }).click()
      await confirmDialog(page, 'Deactivate')
      await expect(row(page, text)).toHaveCount(0)
    }
  })
})
