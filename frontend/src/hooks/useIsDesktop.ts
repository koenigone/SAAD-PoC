import { useSyncExternalStore } from 'react';

// matches the desktop breakpoint in the styles
const query = window.matchMedia('(min-width: 768px)');

const useIsDesktop = () => {
  return useSyncExternalStore(
    onChange => {
      query.addEventListener('change', onChange);
      return () => query.removeEventListener('change', onChange);
    },
    () => query.matches
  );
};

export default useIsDesktop;
