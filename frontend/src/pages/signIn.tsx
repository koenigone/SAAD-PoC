import { useState } from 'react';
import { icons, photos } from '../assets';
import { userManager } from '../auth/auth';
import Button from '../components/common/button';
import InfoDialog, { type InfoTopic } from '../components/modals/infoDialog';
import useIsDesktop from '../hooks/useIsDesktop';

interface SignInProps {
  problem?: string;
}

const SignIn = ({ problem }: SignInProps) => {
  const isDesktop = useIsDesktop();
  const [topic, setTopic] = useState<InfoTopic | null>(null);
  const [busy, setBusy] = useState(false);

  const handleSignIn = async () => {
    if (busy) return;
    setBusy(true);

    try {
      // always ask for login details on shared devices
      await userManager.signinRedirect({ prompt: 'login' });
    } catch {
      setBusy(false);
    }
  };

  return (
    <div className="signin">
      <div
        className="signin__brand"
        style={{ backgroundImage: `url(${isDesktop ? photos.brandPanel : photos.heroMobile})` }}
      >
        <img src={icons.shield48} alt="" width={48} height={48} />
        <p className="signin__name">Attendance</p>
        <p className="signin__tagline">Register for your classes and check your attendance.</p>
      </div>

      {/* university sign in */}
      <main className="signin__panel" id="main">
        <div className="signin__form">
          <h1>Sign in</h1>
          <p className="signin__intro">
            Use your university account. You will go to the university sign-in page and come straight
            back.
          </p>
          {problem && (
            <p className="code-field__error" role="alert">
              <img src={icons.alert} alt="" />
              {problem}
            </p>
          )}

          <Button full aria-disabled={busy} onClick={handleSignIn}>
            Sign in with university account
          </Button>
          <button type="button" className="link" onClick={() => setTopic('signin-help')}>
            Need help signing in?
          </button>
          <div className="signin__statement">
            <button type="button" className="link" onClick={() => setTopic('accessibility')}>
              Accessibility statement
            </button>
          </div>
        </div>
      </main>

      <InfoDialog topic={topic} onClose={() => setTopic(null)} sheet={!isDesktop} />
    </div>
  );
};

export default SignIn;
