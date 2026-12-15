import { useEffect, useState } from 'react'
import { completeSignInIfReturning, userManager } from './auth/auth'
import { getMe, type UserProfile } from './api/attendance'
import AppChrome from './components/AppChrome'
import { LoadingState, ProblemState } from './components/States'
import { navigate, useRoute } from './hooks/useRoute'
import MyAttendancePage from './pages/MyAttendancePage'
import RegisterPage from './pages/RegisterPage'
import SignInPage from './pages/SignInPage'
import TutorPage from './pages/TutorPage'

type Session =
  | { kind: 'loading' }
  | { kind: 'signed-out'; problem?: string }
  | { kind: 'signed-in'; me: UserProfile }
  | { kind: 'no-access' }
  | { kind: 'unavailable' }

const titles = { '/register': 'Register attendance', '/attendance': 'My attendance', '/tutor': 'Attendance code', '/': 'Sign in' }

function App() {
  const route = useRoute()
  const [session, setSession] = useState<Session>({ kind: 'loading' })

  useEffect(() => {
    completeSignInIfReturning()
      .then(() => userManager.getUser())
      .then(async (user) => {
        if (!user) return setSession({ kind: 'signed-out' })
        const me = await getMe()
        if (me.status === 200 && me.data) setSession({ kind: 'signed-in', me: me.data })
        else if (me.status === 401) setSession({ kind: 'signed-out' })
        else if (me.status === 403) setSession({ kind: 'no-access' })
        else setSession({ kind: 'unavailable' })
      })
      .catch(() => setSession({ kind: 'signed-out', problem: 'Sign-in did not finish. Try again.' }))
  }, [])

  const role = session.kind === 'signed-in'
    ? (session.me.roles.includes('Tutor') ? 'Tutor' : session.me.roles.includes('Student') ? 'Student' : null)
    : null
  const home = role === 'Tutor' ? '/tutor' : '/register'

  // Each role sees only its own routes.
  useEffect(() => {
    if (session.kind !== 'signed-in' || !role) return
    const allowed = role === 'Tutor' ? route === '/tutor' : route === '/register' || route === '/attendance'
    if (!allowed) navigate(home, true)
  }, [session.kind, role, route, home])

  useEffect(() => {
    document.title = `${session.kind === 'signed-in' ? titles[route] : 'Sign in'} - Attendance`
  }, [route, session.kind])

  if (session.kind === 'loading') return <LoadingState title="Attendance" />
  if (session.kind === 'signed-out') return <SignInPage problem={session.problem} />
  if (session.kind === 'unavailable') return <main id="main"><ProblemState title="Attendance" kind="unavailable" onRetry={() => window.location.reload()} /></main>
  if (session.kind === 'no-access' || !role) return <main id="main"><ProblemState title="Attendance" kind="no-access" /></main>

  return (
    <AppChrome me={session.me} role={role} route={route}>
      {role === 'Tutor' ? <TutorPage /> : route === '/attendance' ? <MyAttendancePage /> : <RegisterPage />}
    </AppChrome>
  )
}

export default App
