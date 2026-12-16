import { expect, test } from '@playwright/test'
import { currentCode, desktop, enterCode, expectNoAxeViolations, mobile, password, signIn, users } from './helpers'

test('sign-in screen at mobile and desktop', async ({ browser }) => {
  for (const viewport of [mobile, desktop]) {
    const page = await (await browser.newContext({ viewport })).newPage()
    await page.goto('/')
    await expect(page.getByRole('heading', { level: 1, name: 'Sign in' })).toBeVisible()
    await expectNoAxeViolations(page, `sign in ${viewport.width}`)
    await page.getByRole('button', { name: 'Need help signing in?' }).click()
    await expect(page.getByRole('dialog', { name: 'Need help signing in?' })).toBeVisible()
    await expectNoAxeViolations(page, `sign-in help ${viewport.width}`)
    await page.keyboard.press('Escape')
    await expect(page.getByRole('button', { name: 'Need help signing in?' })).toBeFocused()
  }
})

test('student registers with the code on the tutor screen; the live count goes up', async ({ browser }) => {
  const tutor = await signIn(browser, users.sam, desktop)
  await expect(tutor.locator('.code-panel__code')).toHaveText(/^\d{3} \d{3}$/)
  await expectNoAxeViolations(tutor, 'tutor code display')
  const count = async () => Number(await tutor.locator('.count-card__number').innerText())
  const before = await count()

  // Countdown moves every second.
  const countdown = tutor.locator('.code-panel__countdown')
  const first = await countdown.innerText()
  await expect(countdown).not.toHaveText(first, { timeout: 3000 })

  // Full-screen view of the code panel; Esc leaves it.
  await tutor.getByRole('button', { name: 'Show full screen' }).click()
  await expect.poll(() => tutor.evaluate(() => document.fullscreenElement?.className ?? '')).toContain('code-panel')
  await tutor.keyboard.press('Escape')
  await tutor.evaluate(() => document.fullscreenElement && document.exitFullscreen())

  const ben = await signIn(browser, users.ben, mobile)
  await expect(ben.getByRole('heading', { level: 1, name: 'Register attendance' })).toBeVisible()
  await expect(ben.getByText('Not recorded')).toBeVisible()
  await expectNoAxeViolations(ben, 'register mobile')

  // Wrong code: message, the typed code is kept and the field is marked invalid.
  await enterCode(ben, '000000')
  await expect(ben.getByRole('alert')).toHaveText('That code has expired or is not correct. Enter the code now on screen.')
  await expect(ben.getByLabel('Attendance code')).toHaveValue('000 000')
  await expect(ben.getByLabel('Attendance code')).toHaveAttribute('aria-invalid', 'true')
  await expectNoAxeViolations(ben, 'code not accepted mobile')

  await enterCode(ben, await currentCode(tutor))
  await expect(ben.getByRole('heading', { name: 'Attendance recorded' })).toBeFocused()
  await expect(ben.getByRole('status').filter({ hasText: 'Attendance recorded.' })).toBeAttached()
  await expect(ben.getByText(/^Recorded at \d\d:\d\d on \w{3} \d{1,2} \w{3}$/)).toBeVisible()
  await expectNoAxeViolations(ben, 'attendance recorded mobile')

  // The tutor's count updates without reloading (polls every 5 s).
  await expect.poll(count, { timeout: 12_000 }).toBe(before + 1)

  // Signing in again shows the already-registered state, not the form.
  const benAgain = await signIn(browser, users.ben, desktop)
  await expect(benAgain.getByRole('heading', { name: 'Attendance recorded' })).toBeVisible()
  await expect(benAgain.getByText('You are already registered for this session.')).toBeVisible()
})

test('a Learning Contract student sees that they have extra time, never why', async ({ browser }) => {
  const chloe = await signIn(browser, users.chloe, desktop)
  await expect(chloe.getByText('You have extra time to enter the code.')).toBeVisible()
  await expect(chloe.locator('body')).not.toContainText('Learning Contract')
  await expectNoAxeViolations(chloe, 'register desktop with extra time')

  const tutor = await signIn(browser, users.sam, desktop)
  await enterCode(chloe, await currentCode(tutor))
  await expect(chloe.getByRole('heading', { name: 'Attendance recorded' })).toBeVisible()
  await expect(chloe.getByText('Software Architecture and Design, Practical - Group A')).toBeVisible()
  await expectNoAxeViolations(chloe, 'attendance recorded desktop')
})

test('too many attempts are refused with the wireframe message', async ({ browser }) => {
  const amira = await signIn(browser, users.amira, mobile)
  for (let i = 0; i < 6; i++) {
    await enterCode(amira, '000000')
    await expect(amira.getByRole('button', { name: 'Register attendance' })).not.toHaveAttribute('aria-disabled', 'true')
  }
  await expect(amira.getByRole('alert')).toHaveText('Too many attempts. Wait a minute, then enter the code now on screen.')
  await expectNoAxeViolations(amira, 'too many attempts mobile')
})

test('my attendance and the help overlay, by keyboard', async ({ browser }) => {
  for (const viewport of [mobile, desktop]) {
    const ben = await signIn(browser, users.ben, viewport)
    await ben.getByRole('link', { name: 'My attendance', exact: true }).click()
    await expect(ben.getByRole('heading', { level: 1, name: 'My attendance' })).toBeVisible()
    await expect(ben.getByText(/^\d+%$/)).toBeVisible()
    await expect(ben.getByText(/Compliant|Non-compliant/).first()).toBeVisible()
    await expect(ben.locator('.session-row').first()).toBeVisible()
    await expectNoAxeViolations(ben, `my attendance ${viewport.width}`)

    const help = ben.getByRole('button', { name: 'How is this calculated?' })
    await help.focus()
    await ben.keyboard.press('Enter')
    const dialog = ben.getByRole('dialog', { name: 'How your attendance is calculated' })
    await expect(dialog).toBeVisible()
    await expect(dialog.getByText(/^Your figure: \d+ attended out of \d+ counted sessions? = \d+%$/)).toBeVisible()
    await expectNoAxeViolations(ben, `help overlay ${viewport.width}`)
    await ben.keyboard.press('Escape')
    await expect(dialog).toBeHidden()
    await expect(help).toBeFocused()
  }
})

test('nothing to register shows the next class from the API', async ({ browser }) => {
  const ben = await signIn(browser, users.ben, desktop)
  // No seeded student is outside the session in progress, so this one answer is replaced; the next class is real.
  await ben.route('**/attendance/open', (route) => route.fulfill({ status: 204 }))
  await ben.getByRole('link', { name: 'My attendance', exact: true }).click()
  await ben.getByRole('link', { name: 'Register', exact: true }).click()
  await expect(ben.getByRole('heading', { name: 'Nothing to register right now' })).toBeVisible()
  await expect(ben.getByText(/^Next class: .+, \w{3} \d{1,2} \w{3}, \d\d:\d\d$/)).toBeVisible()
  await expectNoAxeViolations(ben, 'nothing to register desktop')
})

test('server unavailable and no-class states', async ({ browser }) => {
  const ben = await signIn(browser, users.ben, mobile)
  await ben.route('**/attendance/open', (route) => route.abort())
  await ben.getByRole('link', { name: 'My attendance', exact: true }).click()
  await ben.getByRole('link', { name: 'Register', exact: true }).click()
  await expect(ben.getByRole('heading', { name: 'Service not available' })).toBeVisible()
  await expectNoAxeViolations(ben, 'service not available')

  const lee = await signIn(browser, users.lee, desktop)
  await expect(lee.getByRole('heading', { level: 1, name: 'No class in progress' })).toBeVisible()
  await expectNoAxeViolations(lee, 'tutor with no class')
})

test('layout reflows without sideways scrolling at 320 px (400% zoom) and 640 px (200% zoom)', async ({ browser }) => {
  for (const width of [320, 640]) {
    const ben = await signIn(browser, users.ben, { width, height: 800 })
    for (const link of ['My attendance', 'Register']) {
      await ben.getByRole('link', { name: link, exact: true }).click()
      await expect(ben.locator('main h1')).toBeVisible()
      const overflow = await ben.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
      expect(overflow, `${link} at ${width}px`).toBeLessThanOrEqual(0)
    }
  }
  const tutor = await signIn(browser, users.sam, { width: 320, height: 800 })
  await expect(tutor.locator('.code-panel__code')).toBeVisible()
  expect(await tutor.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0)
})

test('signing out lets another user sign in on the same browser', async ({ browser }) => {
  const context = await browser.newContext({ viewport: desktop })
  const page = await context.newPage()
  const signInAs = async (username: string) => {
    await page.getByRole('button', { name: 'Sign in with university account' }).click()
    // The sign-in form always shows (prompt=login), even while a Keycloak session exists.
    await page.fill('#username', username)
    await page.fill('#password', password())
    await page.click('#kc-login')
    await expect(page.locator('main h1')).toBeVisible()
  }

  await page.goto('/')
  await signInAs(users.sam)
  await expect(page.getByText('Dr Sam Patel - Tutor')).toBeVisible()

  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByRole('heading', { level: 1, name: 'Sign in' })).toBeVisible()

  await signInAs(users.ben)
  await expect(page.getByText('Ben Taylor - Student')).toBeVisible()
  await expect(page.getByRole('heading', { level: 1, name: 'Register attendance' })).toBeVisible()

  // Reloading loses the in-memory tokens. Signing in again still asks for the password,
  // and Keycloak's "Restart login" lets a different user sign in.
  await page.reload()
  await page.getByRole('button', { name: 'Sign in with university account' }).click()
  await expect(page.locator('#password')).toBeVisible()
  await page.getByRole('button', { name: 'Restart login' }).click()
  await page.fill('#username', users.chloe)
  await page.fill('#password', password())
  await page.click('#kc-login')
  await expect(page.getByText('Chloe Evans - Student')).toBeVisible()
})

test('choosing another module shows its own figure and sessions', async ({ browser }) => {
  const ben = await signIn(browser, users.ben, mobile)
  await ben.getByRole('link', { name: 'My attendance', exact: true }).click()
  const select = ben.getByLabel('Module')
  await expect(select.locator('option')).toHaveText(['Applied Software Engineering', 'Management of IT Systems', 'Software Architecture and Design'])

  // Each module has its own photo.
  const thumb = ben.locator('.module-select__thumb')
  const pictures = new Set<string | null>()

  await select.selectOption({ label: 'Management of IT Systems' })
  await expect(ben.getByText('100%')).toBeVisible()
  await expect(ben.locator('.session-row__title').first()).toHaveText('Lecture')
  pictures.add(await thumb.getAttribute('src'))

  await select.selectOption({ label: 'Applied Software Engineering' })
  await expect(ben.getByText('60%')).toBeVisible()
  await expect(ben.getByText('Non-compliant')).toBeVisible()
  await expect(ben.locator('.session-row__title').first()).toHaveText('Seminar')
  pictures.add(await thumb.getAttribute('src'))

  await select.selectOption({ label: 'Software Architecture and Design' })
  await expect(ben.locator('.session-row__title').first()).toHaveText('Practical - Group A')
  pictures.add(await thumb.getAttribute('src'))
  expect(pictures.size).toBe(3)
  await expectNoAxeViolations(ben, 'my attendance, second module')
})

test('view my attendance from the module summary opens that module, not the first in the list', async ({ browser }) => {
  const amira = await signIn(browser, users.amira, desktop)
  const summary = amira.getByRole('complementary', { name: 'Module summary' })
  await expect(summary).toBeVisible()
  await summary.getByRole('button', { name: 'View my attendance' }).click()

  await expect(amira.getByRole('heading', { level: 1, name: 'My attendance' })).toBeVisible()
  await expect(amira).toHaveURL(/\/attendance\?module=00000000-0000-0000-0000-000000000401$/)
  await expect(amira.getByLabel('Module').locator('option:checked')).toHaveText('Software Architecture and Design')
  await expect(amira.locator('.session-row__title').first()).toHaveText('Practical - Group A')

  // Choosing another module here updates the address to match.
  await amira.getByLabel('Module').selectOption({ label: 'Applied Software Engineering' })
  await expect(amira.locator('.session-row__title').first()).toHaveText('Seminar')
  await expect(amira).not.toHaveURL(/module=00000000-0000-0000-0000-000000000401/)
})
