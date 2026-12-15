import { useSyncExternalStore } from 'react'

export type Route = '/register' | '/attendance' | '/tutor' | '/'

function current(): Route {
  const path = window.location.pathname
  return path === '/register' || path === '/attendance' || path === '/tutor' ? path : '/'
}

/** A tiny router over the browser history; no package needed for four routes. */
export function useRoute(): Route {
  return useSyncExternalStore(
    (onChange) => {
      window.addEventListener('popstate', onChange)
      return () => window.removeEventListener('popstate', onChange)
    },
    current,
  )
}

export function navigate(to: Route, replace = false) {
  if (window.location.pathname === to) return
  if (replace) window.history.replaceState({}, '', to)
  else window.history.pushState({}, '', to)
  window.dispatchEvent(new PopStateEvent('popstate'))
}
