import { useEffect, useState } from 'react'
import { completeSignInIfReturning, userManager } from './auth/auth'
import { getMe, type UserProfile } from './api/attendance'
import type { ApiResult } from './api/client'
import ApiStatus from './components/ApiStatus'
import StudentPage from './pages/StudentPage'
import TutorPage from './pages/TutorPage'

/** Basic test front end for the PoC backend. The real interface from the Figma wireframes comes later. */
function App() {
  const [signedIn, setSignedIn] = useState<boolean | null>(null)
  const [me, setMe] = useState<ApiResult<UserProfile> | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    completeSignInIfReturning()
      .then(() => userManager.getUser())
      .then(async (user) => {
        setSignedIn(!!user)
        if (user) setMe(await getMe())
      })
      .catch(() => setError('Sign-in failed. Try again.'))
  }, [])

  const roles = me?.data?.roles ?? []

  return (
    <main>
      <h1>Attendance Monitoring System PoC (test page)</h1>
      {error && <p role="alert">{error}</p>}
      {signedIn === false && <button type="button" onClick={() => void userManager.signinRedirect()}>Sign in</button>}
      {signedIn && (
        <>
          <p>
            Signed in as <strong>{me?.data?.displayName ?? '…'}</strong> ({me?.data?.universityId}), roles:{' '}
            {roles.join(', ') || 'none'}{' '}
            <button type="button" onClick={() => void userManager.signoutRedirect()}>Sign out</button>
          </p>
          <ApiStatus label="GET /me" result={me} />
          {roles.includes('Student') && <StudentPage />}
          {roles.includes('Tutor') && <TutorPage />}
        </>
      )}
    </main>
  )
}

export default App
