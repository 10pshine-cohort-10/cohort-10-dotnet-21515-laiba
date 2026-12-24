// Every browser tab has its own session: signing in, signing out or expiring in one tab never affects another,
// and a newly opened tab starts signed out. The session lives in the tab's own sessionStorage (it survives a
// reload; a duplicated tab starts with a copy), or in the tab's memory when the browser refuses sessionStorage.
// It is never kept in localStorage, which every tab of the site shares.
const SESSION_KEY = 'authSession'
const PROBE_KEY = 'authSessionProbe'

// Where earlier versions kept one session shared by all tabs.
const SHARED_LEGACY_KEYS = ['authSession', 'accessToken', 'accessTokenExpiresAtUtc'] as const

// setTimeout fires immediately for delays above 2^31 - 1 ms (about 24.8 days).
const MAX_TIMER_DELAY_MS = 2_147_483_647

export interface StoredToken {
  accessToken: string
  expiresAt: number
}

interface StoredSession {
  accessToken: string
  expiresAtUtc: string
}

/** Where this tab keeps its session. */
interface SessionArea {
  read(): string | null
  write(value: string): void
  remove(): void
}

function memoryArea(initial: string | null = null): SessionArea {
  let value = initial
  return {
    read: () => value,
    write: (next) => {
      value = next
    },
    remove: () => {
      value = null
    },
  }
}

/** This tab's sessionStorage, or this tab's memory when the browser refuses it (storage disabled or full). */
function openSessionArea(): SessionArea {
  let storage: Storage
  try {
    storage = sessionStorage
    storage.setItem(PROBE_KEY, PROBE_KEY)
    storage.removeItem(PROBE_KEY)
  } catch {
    return memoryArea()
  }
  return {
    read: () => storage.getItem(SESSION_KEY),
    write: (value) => storage.setItem(SESSION_KEY, value),
    remove: () => storage.removeItem(SESSION_KEY),
  }
}

let area = openSessionArea()

// A storage area this tab stopped using while it may still hold a session the tab has since ended or replaced:
// the storage refused both removing and overwriting it. Removing it is tried again whenever the token is used
// and when the page is left, so it goes as soon as the storage works again in this tab.
let staleArea: SessionArea | null = null

let storageLostHandler: (() => void) | null = null

/**
 * Registers what to do when this tab's storage stops being readable. The session can no longer be read, so
 * requests would go out without a token: its owner should end the session.
 */
export function setStorageLostHandler(handler: (() => void) | null): void {
  storageLostHandler = handler
}

function retryStaleCleanup(): void {
  if (staleArea === null) {
    return
  }
  try {
    staleArea.remove()
  } catch {
    // Still refused; tried again on the next use and when the page is left.
    return
  }
  staleArea = null
  window.removeEventListener('pagehide', retryStaleCleanup)
}

/**
 * Stops using a storage area that has started failing, for an empty one in this tab's memory. The stored
 * session is removed, or else overwritten with an unreadable value, so a reload cannot pick the old token up
 * again; when the storage refuses both, removing it is retried later (see `staleArea`).
 */
function abandonArea(): void {
  const abandoned = area
  area = memoryArea()
  try {
    abandoned.remove()
    return
  } catch {
    // Try overwriting it instead.
  }
  try {
    abandoned.write('')
  } catch {
    staleArea = abandoned
    window.addEventListener('pagehide', retryStaleCleanup)
  }
}

/** The stored value, or `null` (and an empty memory area from now on) when the storage fails to read. */
function readArea(): string | null {
  try {
    return area.read()
  } catch {
    abandonArea()
    storageLostHandler?.()
    return null
  }
}

/** Removes the stored value; when the storage fails to, the old value is still never read again. */
function removeFromArea(): void {
  try {
    area.remove()
  } catch {
    abandonArea()
  }
}

function parseSession(raw: string | null): StoredSession | null {
  if (raw === null) {
    return null
  }
  let value: unknown
  try {
    value = JSON.parse(raw)
  } catch {
    return null
  }
  if (typeof value !== 'object' || value === null) {
    return null
  }
  const { accessToken, expiresAtUtc } = value as Record<string, unknown>
  return typeof accessToken === 'string' && accessToken !== '' && typeof expiresAtUtc === 'string'
    ? { accessToken, expiresAtUtc }
    : null
}

function toUsableToken(session: StoredSession | null, now: number): StoredToken | null {
  if (session === null) {
    return null
  }
  const expiresAt = Date.parse(session.expiresAtUtc)
  return Number.isNaN(expiresAt) || expiresAt <= now
    ? null
    : { accessToken: session.accessToken, expiresAt }
}

/** This tab's token, or `null` when it has none or it is malformed or expired. */
export function getStoredToken(now: number = Date.now()): StoredToken | null {
  retryStaleCleanup()
  return toUsableToken(parseSession(readArea()), now)
}

/** Keeps the token and its expiry together, as one value, for this tab only. */
export function storeToken(accessToken: string, expiresAtUtc: string): void {
  const session: StoredSession = { accessToken, expiresAtUtc }
  const value = JSON.stringify(session)
  retryStaleCleanup()
  try {
    area.write(value)
  } catch {
    // sessionStorage refused the write (for example, it is full): keep this tab's session in its memory instead.
    removeFromArea()
    area = memoryArea(value)
  }
}

/**
 * Forgets this tab's session. Other tabs keep theirs. Never throws, so signing out always completes.
 *
 * Returns `false` when a copy of a session this tab has ended may still be in sessionStorage, because the
 * storage refuses every change. This tab never reads it again, and it is removed as soon as the storage works
 * again in this tab. If the storage only works again after a reload, that reload can still find it: when the
 * browser refuses every change to the tab's storage, nothing in the page can remove what is already there.
 */
export function clearStoredToken(): boolean {
  retryStaleCleanup()
  removeFromArea()
  return staleArea === null
}

/**
 * Runs once when the tab starts. Deletes the session that earlier versions shared between all tabs, without
 * adopting it (that would sign every new tab in as that user), and drops this tab's session if it can no
 * longer be used. Never throws.
 */
export function tidyStoredSession(now: number = Date.now()): void {
  try {
    for (const key of SHARED_LEGACY_KEYS) {
      localStorage.removeItem(key)
    }
  } catch {
    // localStorage is unavailable, so nothing can have been stored there.
  }

  retryStaleCleanup()
  const raw = readArea()
  if (raw !== null && toUsableToken(parseSession(raw), now) === null) {
    removeFromArea()
  }
}

/** Milliseconds until `expiresAt`, never negative and never more than a timer can wait. */
export function delayUntil(expiresAt: number, now: number = Date.now()): number {
  return Math.min(Math.max(expiresAt - now, 0), MAX_TIMER_DELAY_MS)
}
