import { useEffect, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'

function parseLink<TKey extends string>(
  hash: string,
  keys: readonly TKey[],
): Record<TKey, string> | null {
  const params = new URLSearchParams(hash.slice(1))
  const entries = keys.map((key) => [key, params.get(key)?.trim() ?? ''] as const)
  return entries.every(([, value]) => value !== '')
    ? (Object.fromEntries(entries) as Record<TKey, string>)
    : null
}

/**
 * Reads the values an emailed link carries in its URL fragment (`#userId=...&token=...`), then removes the
 * fragment from the address bar so the single-use token does not stay in the browser's history. A new
 * fragment, e.g. a link pasted into the same tab, is read again. Returns `null` when any of `keys` is missing.
 */
export function useLinkValues<TKey extends string>(
  keys: readonly TKey[],
): Record<TKey, string> | null {
  const location = useLocation()
  const navigate = useNavigate()
  const [read, setRead] = useState(() => ({
    hash: location.hash,
    values: parseLink(location.hash, keys),
  }))
  // Read during render, so the values are up to date before the effect below removes the fragment. An
  // empty fragment is the one this hook just removed, so the values already read are kept.
  if (location.hash && location.hash !== read.hash) {
    setRead({ hash: location.hash, values: parseLink(location.hash, keys) })
  }

  useEffect(() => {
    if (location.hash) {
      void navigate({ pathname: location.pathname, search: location.search }, { replace: true })
    }
  }, [location.hash, location.pathname, location.search, navigate])

  return read.values
}

/** A key that changes with the link, so a page can start afresh (outcome, errors) for each new link. */
export function linkKey(values: Record<string, string> | null): string {
  return values === null ? '' : JSON.stringify(values)
}
