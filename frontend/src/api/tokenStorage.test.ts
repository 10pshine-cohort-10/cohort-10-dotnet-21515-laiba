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

  it('treats the session as gone, and switches to empty memory, when reads start failing later', async () => {
    const { storage, backing, fail } = storageThatFailsLater()
    const tab = await loadInTab(storage)
    tab.storeToken('token-1', LATER)
    fail.getItem = true

    expect(tab.getStoredToken(NOW)).toBeNull()
    expect(() => tab.tidyStoredSession(NOW)).not.toThrow()

    fail.getItem = false
    expect(tab.getStoredToken(NOW)).toBeNull()
    // The storage is no longer used: a new session stays in memory.
    tab.storeToken('token-2', LATER)
    expect(tab.getStoredToken(NOW)?.accessToken).toBe('token-2')
    // The unreadable storage's copy was removed, and the new session never went there.
    expect(backing.has(SESSION_KEY)).toBe(false)
  })

  it('never reads the old token again when removing it starts failing later', async () => {
    const { storage, backing, fail } = storageThatFailsLater()
    const tab = await loadInTab(storage)
    tab.storeToken('token-1', LATER)
    fail.removeItem = true

    expect(() => tab.clearStoredToken()).not.toThrow()

    expect(tab.getStoredToken(NOW)).toBeNull()
    // The value left behind is overwritten, so a reload cannot sign back in with it either.
    expect(backing.get(SESSION_KEY)).not.toContain('token-1')
  })

  it('never throws from clearStoredToken or tidyStoredSession when the storage refuses every change', async () => {
    const { storage, fail } = storageThatFailsLater()
    const tab = await loadInTab(storage)
    tab.storeToken('token-1', EARLIER)
    fail.getItem = false
    fail.removeItem = true
    fail.setItem = true

    expect(() => tab.tidyStoredSession(NOW)).not.toThrow()
    expect(() => tab.clearStoredToken()).not.toThrow()
    expect(tab.getStoredToken(NOW)).toBeNull()
  })
})

describe('tokenStorage when sessionStorage stops working', () => {
  it('tells the session owner when the session can no longer be read, and only then', async () => {
    const { storage, fail } = storageThatFailsLater()
    const tab = await loadInTab(storage)
    const onStorageLost = vi.fn()
    tab.setStorageLostHandler(onStorageLost)
    tab.storeToken('token-1', LATER)

    tab.getStoredToken(NOW)
    expect(onStorageLost).not.toHaveBeenCalled()
    fail.getItem = true
    tab.getStoredToken(NOW)

    expect(onStorageLost).toHaveBeenCalledOnce()
  })

  it('reports a sign-out whose stored copy could not be removed, and removes it once the storage works again', async () => {
    const { storage, backing, fail } = storageThatFailsLater()
    const tab = await loadInTab(storage)
    tab.storeToken('token-1', LATER)
    fail.removeItem = true
    fail.setItem = true

    expect(tab.clearStoredToken()).toBe(false)
    expect(tab.getStoredToken(NOW)).toBeNull()
    // Honestly still there: the browser refused every change.
    expect(backing.get(SESSION_KEY)).toContain('token-1')

    fail.removeItem = false
    fail.setItem = false
    tab.getStoredToken(NOW)

    expect(backing.has(SESSION_KEY)).toBe(false)
    expect(tab.clearStoredToken()).toBe(true)
  })

  it('removes the stale copy when the page is left, if the storage works by then', async () => {
    const { storage, backing, fail } = storageThatFailsLater()
    const tab = await loadInTab(storage)
    tab.storeToken('token-1', LATER)
    fail.removeItem = true
    fail.setItem = true
    tab.clearStoredToken()
    fail.removeItem = false

    window.dispatchEvent(new Event('pagehide'))

    expect(backing.has(SESSION_KEY)).toBe(false)
  })

  it("removes the previous account's stored token once the storage works again after a replacement failed", async () => {
    const { storage, backing, fail } = storageThatFailsLater()
    const tab = await loadInTab(storage)
    tab.storeToken('token-a', LATER)
    fail.removeItem = true
    fail.setItem = true

    tab.storeToken('token-b', LATER)
    expect(tab.getStoredToken(NOW)?.accessToken).toBe('token-b')
    expect(backing.get(SESSION_KEY)).toContain('token-a')
    fail.removeItem = false
    fail.setItem = false
    tab.getStoredToken(NOW)

    expect(backing.has(SESSION_KEY)).toBe(false)
    // The new session stays in this tab's memory, never in the storage that failed.
    expect(tab.getStoredToken(NOW)?.accessToken).toBe('token-b')
  })

  it('reports a normal sign-out as complete', () => {
    storeToken('token-1', LATER)

    expect(clearStoredToken()).toBe(true)
  })
})

/** A working sessionStorage whose methods can be made to throw after the tab has started. */
function storageThatFailsLater() {
  const fail = { getItem: false, removeItem: false, setItem: false }
  const backing = new Map<string, string>()
  const refuse = (name: string) => {
    throw new DOMException(`${name} failed.`, 'SecurityError')
  }
  const storage: Storage = {
    ...refusingStorage(),
    getItem: (key) => (fail.getItem ? refuse('getItem') : (backing.get(key) ?? null)),
    removeItem: (key) => (fail.removeItem ? refuse('removeItem') : void backing.delete(key)),
    setItem: (key, value) => (fail.setItem ? refuse('setItem') : void backing.set(key, value)),
  }
  return { storage, backing, fail }
}

describe('delayUntil', () => {
  it('is never negative', () => {
    expect(delayUntil(1_000, 5_000)).toBe(0)
  })

  it('never exceeds what setTimeout can wait, which would otherwise fire at once', () => {
    expect(delayUntil(Number.MAX_SAFE_INTEGER, 0)).toBe(2_147_483_647)
  })
})
