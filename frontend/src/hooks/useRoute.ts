import { useSyncExternalStore } from 'react';
import type { Route } from '../types';

const getCurrentRoute = (): Route => {
  const path = window.location.pathname;
  return path === '/register' || path === '/attendance' || path === '/tutor' ? path : '/';
};

// keep the page in sync with the back and forward buttons
const useRoute = (): Route => {
  return useSyncExternalStore(onChange => {
    window.addEventListener('popstate', onChange);
    return () => window.removeEventListener('popstate', onChange);
  }, getCurrentRoute);
};

// moduleId opens My attendance on that module (?module=...)
export const navigate = (to: Route, replace = false, moduleId?: string) => {
  const url = moduleId ? `${to}?module=${encodeURIComponent(moduleId)}` : to;
  if (window.location.pathname + window.location.search === url) return;

  if (replace) window.history.replaceState({}, '', url);
  else window.history.pushState({}, '', url);

  window.dispatchEvent(new PopStateEvent('popstate'));
};

export default useRoute;
