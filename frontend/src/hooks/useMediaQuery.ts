import { useCallback, useSyncExternalStore } from 'react'

/** Whether a CSS media query matches, kept up to date as the window resizes. */
export function useMediaQuery(query: string, fallback = true): boolean {
  const subscribe = useCallback(
    (onChange: () => void) => {
      if (typeof window.matchMedia !== 'function') {
        return () => {}
      }
      const media = window.matchMedia(query)
      media.addEventListener('change', onChange)
      return () => media.removeEventListener('change', onChange)
    },
    [query],
  )

  // Environments without matchMedia (tests, very old browsers) get the fallback.
  const getSnapshot = () =>
    typeof window.matchMedia === 'function' ? window.matchMedia(query).matches : fallback

  return useSyncExternalStore(subscribe, getSnapshot)
}
