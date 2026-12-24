import {
  clearStoredToken,
  delayUntil,
  getStoredToken,
  storeToken,
  tidyStoredSession,
} from './tokenStorage'

const SESSION_KEY = 'authSession'
const NOW = Date.parse('2029-12-31T23:59:00Z')
const LATER = '2030-01-01T00:00:00Z'
const EARLIER = '2029-01-01T00:00:00Z'

/** A fresh copy of the module, as a newly opened tab gets it, with the given `sessionStorage`. */
async function loadInTab(sessionStorageValue: unknown) {
  vi.resetModules()
  vi.stubGlobal('sessionStorage', sessionStorageValue)
  try {
    return await import('./tokenStorage')
  } finally {
    vi.unstubAllGlobals()
  }
}

function refusingStorage(): Storage {
  return {
    length: 0,
    clear: () => undefined,
    getItem: () => null,
    key: () => null,
    removeItem: () => undefined,
    setItem: () => {
      throw new DOMException('The quota has been exceeded.', 'QuotaExceededError')
    },
  }
}

afterEach(() => {
  sessionStorage.clear()
  localStorage.clear()
})

describe('tokenStorage', () => {
  it("keeps the token and its expiry together in this tab's sessionStorage, never in localStorage", () => {
    storeToken('token-1', LATER)

    expect(JSON.parse(sessionStorage.getItem(SESSION_KEY) ?? '')).toEqual({
      accessToken: 'token-1',
      expiresAtUtc: LATER,
    })
    expect(localStorage.length).toBe(0)
  })

  it('returns a stored token that has not expired', () => {
    storeToken('token-1', LATER)

    expect(getStoredToken(NOW)).toEqual({ accessToken: 'token-1', expiresAt: Date.parse(LATER) })
  })

  it('treats an expired token as no token', () => {
    storeToken('token-1', LATER)

    expect(getStoredToken(Date.parse(LATER))).toBeNull()
  })

  it.each([
    ['not JSON', '{'],
    ['not an object', '"token-1"'],
    ['without a token', JSON.stringify({ expiresAtUtc: LATER })],
    ['with an empty token', JSON.stringify({ accessToken: '', expiresAtUtc: LATER })],
    ['without an expiry', JSON.stringify({ accessToken: 'token-1' })],
    ['with an unreadable expiry', JSON.stringify({ accessToken: 'token-1', expiresAtUtc: 'soon' })],
  ])('treats a value %s as no token', (_, raw) => {
    sessionStorage.setItem(SESSION_KEY, raw)

    expect(getStoredToken(NOW)).toBeNull()
  })

  it('never reads a session from localStorage', () => {
    localStorage.setItem(
      SESSION_KEY,
      JSON.stringify({ accessToken: 'shared', expiresAtUtc: LATER }),
    )

    expect(getStoredToken(NOW)).toBeNull()
  })

  it("forgets this tab's session", () => {
    storeToken('token-1', LATER)

    clearStoredToken()

    expect(getStoredToken(NOW)).toBeNull()
    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull()
  })
})

describe('tidyStoredSession', () => {
  it('deletes every session earlier versions shared between tabs, without adopting it', () => {
    localStorage.setItem(
      SESSION_KEY,
      JSON.stringify({ accessToken: 'shared', expiresAtUtc: LATER }),
    )
    localStorage.setItem('accessToken', 'shared-legacy')
    localStorage.setItem('accessTokenExpiresAtUtc', LATER)
    localStorage.setItem('theme', 'dark')

    tidyStoredSession(NOW)

    expect(getStoredToken(NOW)).toBeNull()
    expect(localStorage.getItem(SESSION_KEY)).toBeNull()
    expect(localStorage.getItem('accessToken')).toBeNull()
    expect(localStorage.getItem('accessTokenExpiresAtUtc')).toBeNull()
    expect(localStorage.getItem('theme')).toBe('dark')
  })

  it("removes this tab's session once it can no longer be used", () => {
    storeToken('token-1', EARLIER)

    tidyStoredSession(NOW)

    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull()
  })

  it("keeps this tab's usable session", () => {
    storeToken('token-1', LATER)

    tidyStoredSession(NOW)

    expect(getStoredToken(NOW)?.accessToken).toBe('token-1')
  })
})

describe('tokenStorage when the browser refuses sessionStorage', () => {
  it.each([
    ['sessionStorage is missing', undefined],
    ['sessionStorage refuses writes', refusingStorage()],
  ])("keeps the session in the tab's memory when %s, never in localStorage", async (_, storage) => {
    const tab = await loadInTab(storage)

    tab.storeToken('token-1', LATER)
    expect(tab.getStoredToken(NOW)?.accessToken).toBe('token-1')
    tab.clearStoredToken()

    expect(tab.getStoredToken(NOW)).toBeNull()
    expect(localStorage.length).toBe(0)
    expect(sessionStorage.length).toBe(0)
  })

  it("moves to the tab's memory when sessionStorage starts refusing writes later", async () => {
    let refuse = false
    const backing = new Map<string, string>()
    const storage: Storage = {
      ...refusingStorage(),
      getItem: (key) => backing.get(key) ?? null,
      removeItem: (key) => void backing.delete(key),
      setItem: (key, value) => {
        if (refuse) {
          throw new DOMException('The quota has been exceeded.', 'QuotaExceededError')
        }
        backing.set(key, value)
      },
    }
    const tab = await loadInTab(storage)
    tab.storeToken('token-1', LATER)
    refuse = true

    tab.storeToken('token-2', LATER)

    expect(tab.getStoredToken(NOW)?.accessToken).toBe('token-2')
    expect(backing.has(SESSION_KEY)).toBe(false)
    expect(localStorage.length).toBe(0)
  })
})

describe('delayUntil', () => {
  it('is never negative', () => {
    expect(delayUntil(1_000, 5_000)).toBe(0)
  })

  it('never exceeds what setTimeout can wait, which would otherwise fire at once', () => {
    expect(delayUntil(Number.MAX_SAFE_INTEGER, 0)).toBe(2_147_483_647)
  })
})
