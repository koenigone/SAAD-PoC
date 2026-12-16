import { useEffect } from 'react';
import Layout from './layout';
import useRoute, { navigate } from './hooks/useRoute';
import useSession from './hooks/useSession';
import { LoadingState, ProblemState } from './components/common/states';

import SignIn from './pages/signIn';
import Register from './pages/register';
import MyAttendance from './pages/myAttendance';
import Tutor from './pages/tutor';

const titles = {
  '/register': 'Register attendance',
  '/attendance': 'My attendance',
  '/tutor': 'Attendance code',
  '/': 'Sign in',
};

function App() {
  const route = useRoute();
  const session = useSession();
  const roles = session.kind === 'signed-in' ? session.me.roles : [];
  const role = roles.includes('Tutor') ? 'Tutor' : roles.includes('Student') ? 'Student' : null;

  // redirect by role
  useEffect(() => {
    if (role === 'Tutor' && route !== '/tutor') navigate('/tutor', true);
    if (role === 'Student' && route !== '/register' && route !== '/attendance') {
      navigate('/register', true);
    }
  }, [role, route]);

  useEffect(() => {
    document.title = `${session.kind === 'signed-in' ? titles[route] : 'Sign in'} - Attendance`;
  }, [route, session.kind]);

  if (session.kind === 'loading') return <LoadingState title="Attendance" />;
  if (session.kind === 'signed-out') return <SignIn problem={session.problem} />;
  if (session.kind === 'unavailable') {
    return (
      <main id="main">
        <ProblemState title="Attendance" kind="unavailable" onRetry={() => window.location.reload()} />
      </main>
    );
  }

  if (session.kind === 'no-access' || !role) {
    return (
      <main id="main">
        <ProblemState title="Attendance" kind="no-access" />
      </main>
    );
  }

  return (
    <Layout me={session.me} role={role} route={route}>
      {role === 'Tutor' ? <Tutor /> : route === '/attendance' ? <MyAttendance /> : <Register />}
    </Layout>
  );
}

export default App;
