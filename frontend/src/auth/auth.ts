import { InMemoryWebStorage, UserManager, WebStorageStateStore } from 'oidc-client-ts'

/**
 * Sign-in with OpenID Connect, authorisation code flow with PKCE (ADR04, Table 6),
 * against Keycloak standing in for the University Identity Provider.
 * Tokens are kept in memory only, never in localStorage.
 */
export const userManager = new UserManager({
  authority: import.meta.env.VITE_OIDC_AUTHORITY ?? 'http://localhost:8180/realms/attendance',
  client_id: import.meta.env.VITE_OIDC_CLIENT_ID ?? 'attendance-web',
  redirect_uri: window.location.origin + '/',
  post_logout_redirect_uri: window.location.origin + '/',
  response_type: 'code',
  scope: 'openid profile',
  userStore: new WebStorageStateStore({ store: new InMemoryWebStorage() }),
  automaticSilentRenew: true,
})

let returning: Promise<void> | null = null

/** Finishes the sign-in redirect if the URL carries the authorisation code (once, even in React StrictMode). */
export function completeSignInIfReturning(): Promise<void> {
  returning ??= (async () => {
    const params = new URLSearchParams(window.location.search)
    if (params.has('code') && params.has('state')) {
      await userManager.signinRedirectCallback()
      window.history.replaceState({}, '', '/')
    }
  })()
  return returning
}
