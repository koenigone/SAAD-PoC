import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { icons } from '../assets'
import { userManager } from '../auth/auth'
import type { UserProfile } from '../api/attendance'
import { initials } from '../format'
import { navigate, type Route } from '../hooks/useRoute'
import { useIsDesktop } from '../hooks/useIsDesktop'
import Button from './Button'

const studentTabs: { route: Route; label: string; active: string; inactive: string }[] = [
  { route: '/register', label: 'Register', active: icons.registerActive, inactive: icons.registerInactive },
  { route: '/attendance', label: 'My attendance', active: icons.chartActive, inactive: icons.chartInactive },
]

/** Ends the Keycloak session too, so the next sign-in can be a different user. */
const signOut = () => void userManager.signoutRedirect()

function go(event: React.MouseEvent<HTMLAnchorElement>, route: Route) {
  if (event.metaKey || event.ctrlKey || event.shiftKey || event.button !== 0) return
  event.preventDefault()
  navigate(route)
}

/** Opens a small menu with Sign out (not in Figma: no screen had a way to sign out). */
function UserMenu({ trigger }: { trigger: ReactNode }) {
  const [open, setOpen] = useState(false)
  const menuId = useId()
  const ref = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) return
    const close = (e: Event) => {
      if (e instanceof KeyboardEvent ? e.key === 'Escape' : !ref.current?.contains(e.target as Node)) setOpen(false)
    }
    document.addEventListener('keydown', close)
    document.addEventListener('click', close)
    return () => {
      document.removeEventListener('keydown', close)
      document.removeEventListener('click', close)
    }
  }, [open])

  return (
    <div className="user-menu" ref={ref}>
      <button
        type="button"
        className="user-menu__button"
        aria-expanded={open}
        aria-controls={menuId}
        onClick={() => setOpen((o) => !o)}
      >
        {trigger}
      </button>
      {open && (
        <div id={menuId} className="user-menu__list">
          <Button onClick={signOut}>Sign out</Button>
        </div>
      )}
    </div>
  )
}

/** App bar + bottom tab bar on mobile; header + nav on desktop (Figma components). */
function AppChrome({ me, role, route, children }: { me: UserProfile; role: 'Student' | 'Tutor'; route: Route; children: ReactNode }) {
  const desktop = useIsDesktop()

  if (desktop) {
    return (
      <div className="app">
        <a className="skip-link" href="#main">Skip to main content</a>
        <header className="header">
          <span className="brand"><img src={icons.shield28} alt="" />Attendance Monitoring</span>
          <div className="header-account">
            <span className="header-user">{me.displayName} - {role}</span>
            <button type="button" className="header-signout" onClick={signOut}>Sign out</button>
          </div>
        </header>
        {role === 'Student' && (
          <nav className="nav" aria-label="Main">
            {studentTabs.map((tab) => (
              <a key={tab.route} href={tab.route} aria-current={route === tab.route ? 'page' : undefined} onClick={(e) => go(e, tab.route)}>
                {tab.label}
              </a>
            ))}
          </nav>
        )}
        <main id="main" tabIndex={-1}>{children}</main>
      </div>
    )
  }

  return (
    <div className="app">
      <a className="skip-link" href="#main">Skip to main content</a>
      <header className="app-bar">
        <span className="brand"><img src={icons.shield24} alt="" />Attendance</span>
        <UserMenu trigger={<span className="avatar"><span aria-hidden="true">{initials(me.displayName)}</span><span className="visually-hidden">Account menu for {me.displayName}, {role}</span></span>} />
      </header>
      <main id="main" tabIndex={-1}>{children}</main>
      {role === 'Student' && (
        <nav className="tab-bar" aria-label="Main">
          {studentTabs.map((tab) => {
            const active = route === tab.route
            return (
              <a key={tab.route} className="tab" href={tab.route} aria-current={active ? 'page' : undefined} onClick={(e) => go(e, tab.route)}>
                <img src={active ? tab.active : tab.inactive} alt="" />
                {tab.label}
              </a>
            )
          })}
        </nav>
      )}
    </div>
  )
}

export default AppChrome
