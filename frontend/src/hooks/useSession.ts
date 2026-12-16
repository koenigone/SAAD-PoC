import { useEffect, useState } from 'react';
import { completeSignInIfReturning, userManager } from '../auth/auth';
import { getMe } from '../api/attendance';
import type { UserProfile } from '../types';

type Session =
  | { kind: 'loading' }
  | { kind: 'signed-out'; problem?: string }
  | { kind: 'signed-in'; me: UserProfile }
  | { kind: 'no-access' }
  | { kind: 'unavailable' };

const useSession = () => {
  const [session, setSession] = useState<Session>({ kind: 'loading' });

  // finish the redirect before loading the user's profile
  useEffect(() => {
    const loadSession = async () => {
      try {
        await completeSignInIfReturning();
        const user = await userManager.getUser();
        if (!user) return setSession({ kind: 'signed-out' });

        const { status, data } = await getMe();
        if (status === 200 && data) setSession({ kind: 'signed-in', me: data });
        else if (status === 401) setSession({ kind: 'signed-out' });
        else if (status === 403) setSession({ kind: 'no-access' });
        else setSession({ kind: 'unavailable' });
      } catch {
        setSession({ kind: 'signed-out', problem: 'Sign-in did not finish. Try again.' });
      }
    };

    void loadSession();
  }, []);

  return session;
};

export default useSession;
