import AxeBuilder from '@axe-core/playwright'
import { expect, type Browser, type Page } from '@playwright/test'
import { readFileSync } from 'node:fs'
import path from 'node:path'

export const mobile = { width: 390, height: 844 }
export const desktop = { width: 1280, height: 800 }

export const users = {
  amira: 's1000001',
  ben: 's1000002',
  chloe: 's1000003', // has a Learning Contract
  sam: 'e2000001', // tutor of the session in progress
  lee: 'e2000002', // tutor who teaches nothing
}

// The local test password comes from the git-ignored secrets file (or E2E_PASSWORD), never from the repository.
export function password(): string {
  if (process.env.E2E_PASSWORD) return process.env.E2E_PASSWORD
  const file = path.resolve(import.meta.dirname, '..', '..', '.tools', 'poc-secrets.json')
  return JSON.parse(readFileSync(file, 'utf8')).testUserPassword
}

export async function signIn(browser: Browser, username: string, viewport = desktop): Promise<Page> {
  const page = await (await browser.newContext({ viewport })).newPage()
  await page.goto('/')
  await page.getByRole('button', { name: 'Sign in with university account' }).click()
  await page.fill('#username', username)
  await page.fill('#password', password())
  await page.click('#kc-login')
  await expect(page.locator('main h1')).toBeVisible()
  return page
}

/** WCAG 2.2 A and AA rules from axe. Automated checks find some problems, not all. */
export async function expectNoAxeViolations(page: Page, label: string) {
  const results = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
    .analyze()
  const summary = results.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)
  expect(summary, `axe on ${label}`).toEqual([])
}

export async function currentCode(tutor: Page): Promise<string> {
  return (await tutor.locator('.code-panel__code').innerText()).replace(/\D/g, '')
}

export async function enterCode(page: Page, code: string) {
  await page.getByLabel('Attendance code').fill(code)
  await page.getByRole('button', { name: 'Register attendance' }).click()
}
