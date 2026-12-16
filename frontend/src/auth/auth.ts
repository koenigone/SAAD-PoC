import { InMemoryWebStorage, UserManager, WebStorageStateStore } from 'oidc-client-ts';

// keep tokens in memory so they're cleared on refresh
export const userManager = new UserManager({
  authority: import.meta.env.VITE_OIDC_AUTHORITY ?? 'http://localhost:8180/realms/attendance',
  client_id: import.meta.env.VITE_OIDC_CLIENT_ID ?? 'attendance-web',
  redirect_uri: window.location.origin + '/',
  post_logout_redirect_uri: window.location.origin + '/',
  response_type: 'code',
  scope: 'openid profile',
  userStore: new WebStorageStateStore({ store: new InMemoryWebStorage() }),
  automaticSilentRenew: true,
});

let returning: Promise<void> | null = null;

// handle the callback once even when strict mode runs the effect twice
export const completeSignInIfReturning = (): Promise<void> => {
  returning ??= (async () => {
    const params = new URLSearchParams(window.location.search);
    if (params.has('code') && params.has('state')) {
      await userManager.signinRedirectCallback();
      window.history.replaceState({}, '', '/');
    }
  })();
  return returning;
};
