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

export const navigate = (to: Route, replace = false) => {
  if (window.location.pathname === to) return;

  if (replace) window.history.replaceState({}, '', to);
  else window.history.pushState({}, '', to);

  window.dispatchEvent(new PopStateEvent('popstate'));
};

export default useRoute;
