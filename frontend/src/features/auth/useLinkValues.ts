import { useEffect, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'

/**
 * Reads the values an emailed link carries in its URL fragment (`#userId=...&token=...`), once, then removes
 * the fragment from the address bar so the single-use token does not stay in the browser's history.
 * Returns `null` when any of `keys` is missing.
 */
export function useLinkValues<TKey extends string>(
  keys: readonly TKey[],
): Record<TKey, string> | null {
  const location = useLocation()
  const navigate = useNavigate()
  const [values] = useState(() => {
    const params = new URLSearchParams(location.hash.slice(1))
    const entries = keys.map((key) => [key, params.get(key)?.trim() ?? ''] as const)
    return entries.every(([, value]) => value !== '')
      ? (Object.fromEntries(entries) as Record<TKey, string>)
      : null
  })

  useEffect(() => {
    if (location.hash) {
      void navigate({ pathname: location.pathname, search: location.search }, { replace: true })
    }
  }, [location.hash, location.pathname, location.search, navigate])

  return values
}
