import { useState } from 'react'
import { icons, photos } from '../assets'
import { userManager } from '../auth/auth'
import Button from '../components/Button'
import InfoDialog, { type InfoTopic } from '../components/InfoDialogs'
import { useIsDesktop } from '../hooks/useIsDesktop'

/** Figma 1 (mobile) and 8 (desktop): Sign in. The button goes to the university sign-in page (Keycloak). */
function SignInPage({ problem }: { problem?: string }) {
  const desktop = useIsDesktop()
  const [topic, setTopic] = useState<InfoTopic | null>(null)
  const [busy, setBusy] = useState(false)

  return (
    <div className="signin">
      <div className="signin__brand" style={{ backgroundImage: `url(${desktop ? photos.brandPanel : photos.heroMobile})` }}>
        <img src={icons.shield48} alt="" width={48} height={48} />
        <p className="signin__name">Attendance</p>
        <p className="signin__tagline">Register for your classes and check your attendance.</p>
      </div>
      <main className="signin__panel" id="main">
        <div className="signin__form">
          <h1>Sign in</h1>
          <p className="signin__intro">
            Use your university account. You will go to the university sign-in page and come straight back.
          </p>
          {problem && <p className="code-field__error" role="alert"><img src={icons.alert} alt="" />{problem}</p>}
          <Button
            full
            aria-disabled={busy}
            onClick={() => {
              if (busy) return
              setBusy(true)
              // prompt=login: always show the sign-in form, so a left-over university session is not reused without asking.
              void userManager.signinRedirect({ prompt: 'login' }).catch(() => setBusy(false))
            }}
          >
            Sign in with university account
          </Button>
          <button type="button" className="link" onClick={() => setTopic('signin-help')}>Need help signing in?</button>
          <div className="signin__statement">
            <button type="button" className="link" onClick={() => setTopic('accessibility')}>Accessibility statement</button>
          </div>
        </div>
      </main>
      <InfoDialog topic={topic} onClose={() => setTopic(null)} sheet={!desktop} />
    </div>
  )
}

export default SignInPage
