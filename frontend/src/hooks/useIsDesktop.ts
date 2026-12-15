import { useSyncExternalStore } from 'react'

// Same breakpoint as the CSS: the 1280px desktop frames from 768 CSS px, the 390px mobile frames below.
const query = window.matchMedia('(min-width: 768px)')

export function useIsDesktop(): boolean {
  return useSyncExternalStore(
    (onChange) => {
      query.addEventListener('change', onChange)
      return () => query.removeEventListener('change', onChange)
    },
    () => query.matches,
  )
}
