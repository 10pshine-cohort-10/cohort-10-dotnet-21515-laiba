import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, within } from '@testing-library/react'
import { AxiosError, type AxiosAdapter, type AxiosResponse } from 'axios'
import { useEffect } from 'react'
import type { AuthContextValue } from '../../hooks/authContext'
import { adminUser, normalUser } from '../../test/renderWithProviders'
import type { User } from '../../types/user'

const FAR_FUTURE = '2999-01-01T00:00:00Z'
const SESSION_KEY = 'authSession'

const otherMember: User = {
  id: 'b0000000-0000-4000-8000-000000000003',
  name: 'Sam Member',
  email: 'sam@example.com',
  role: 'User',
}

/** One sessionStorage per tab, as the browser gives each tab its own. */
class TabStorage implements Storage {
  private readonly items = new Map<string, string>()

  constructor(copyOf?: TabStorage) {
    copyOf?.items.forEach((value, key) => this.items.set(key, value))
  }

  get length() {
    return this.items.size
  }

  clear() {
    this.items.clear()
  }

  getItem(key: string) {
    return this.items.get(key) ?? null
  }

  key(index: number) {
    return [...this.items.keys()][index] ?? null
  }

  removeItem(key: string) {
    this.items.delete(key)
  }

  setItem(key: string, value: string) {
    this.items.set(key, value)
  }
}

/** A tab's sessionStorage that can start refusing reads or changes while the tab is open, and recover. */
class FlakyTabStorage extends TabStorage {
  readonly fail = { read: false, change: false }

  getItem(key: string) {
    if (this.fail.read) {
      throw new DOMException('The storage cannot be read.', 'SecurityError')
    }
    return super.getItem(key)
  }

  removeItem(key: string) {
    if (this.fail.change) {
      throw new DOMException('The storage refuses changes.', 'SecurityError')
    }
    super.removeItem(key)
  }

  setItem(key: string, value: string) {
    if (this.fail.change) {
      throw new DOMException('The storage refuses changes.', 'SecurityError')
    }
    super.setItem(key, value)
  }

  /** The raw stored session, read past any failure, as a reload would see it once the storage works. */
  peek() {
    return super.getItem(SESSION_KEY)
  }
}

/** The API all tabs talk to. Each account's token is `token-<email>`. */
class FakeBackend {
  private readonly accounts = new Map<string, { user: User; expiresAtUtc: string }>()
  private readonly rejected = new Set<string>()

  add(user: User, expiresAtUtc = FAR_FUTURE) {
    this.accounts.set(user.email, { user, expiresAtUtc })
    return this
  }

  /** The backend stops accepting this account's token (for example, its session stamp changed). */
  reject(user: User) {
    this.rejected.add(`token-${user.email}`)
  }

  adapter(sent: unknown[]): AxiosAdapter {
    return async (config) => {
      const respond = (data: unknown) =>
        ({ data, status: 200, statusText: 'OK', headers: {}, config }) as AxiosResponse
      const fail = (status: number): never => {
        throw new AxiosError('Request failed', 'ERR_BAD_REQUEST', config, null, {
          status,
          statusText: '',
          data: { status, detail: `Status ${status}` },
          headers: {},
          config,
        })
      }

      if (config.method === 'post' && config.url === '/api/auth/login') {
        const { email } = JSON.parse(config.data as string) as { email: string }
        const account = this.accounts.get(email) ?? fail(401)
        return respond({
          accessToken: `token-${email}`,
          tokenType: 'Bearer',
          expiresAtUtc: account.expiresAtUtc,
        })
      }

      const authorization = config.headers.Authorization
      sent.push(authorization)
      const token = typeof authorization === 'string' ? authorization.replace('Bearer ', '') : ''
      const account = [...this.accounts.values()].find(
        (candidate) => `token-${candidate.user.email}` === token,
      )
      if (!account || this.rejected.has(token)) {
        return fail(401)
      }
      if (config.url === '/api/users/me') {
        return respond(account.user)
      }
      if (config.url === '/api/tasks') {
        return respond({ items: [] })
      }
      return fail(404)
    }
  }
}

type TokenStorageModule = typeof import('../../api/tokenStorage')

interface TabOptions {
  /**
   * Runs in an effect of a component inside the AuthProvider whenever the auth state changes, as a page's
   * effect would. Child effects run before the AuthProvider's own, in the same commit.
   */
  onAuthChange?: (auth: AuthContextValue, tokenStorage: TokenStorageModule) => void
}

/**
 * Opens a browser tab: a fresh copy of the app's auth modules (each real tab runs its own copy), bound to the
 * tab's own sessionStorage, or to none when the browser refuses it.
 */
async function openTab(
  backend: FakeBackend,
  storage: Storage | undefined,
  { onAuthChange }: TabOptions = {},
) {
  vi.resetModules()
  vi.stubGlobal('sessionStorage', storage)
  let modules
  try {
    modules = await Promise.all([
      import('./AuthProvider'),
      import('../../hooks/useAuth'),
      import('../../api/client'),
      import('../../api/tokenStorage'),
    ])
  } finally {
    vi.unstubAllGlobals()
  }
  const [{ AuthProvider }, { useAuth }, { apiClient }, tokenStorage] = modules
  const sent: unknown[] = []
  apiClient.defaults.adapter = backend.adapter(sent)

  function Probe() {
    const auth = useAuth()
    useEffect(() => onAuthChange?.(auth, tokenStorage), [auth])
    return (
      <div>
        <p>status: {auth.status}</p>
        <p>user: {auth.user?.name ?? 'none'}</p>
        <p>admin: {String(auth.isAdmin)}</p>
        <p>expired: {String(auth.sessionExpired)}</p>
        {[normalUser, adminUser, otherMember].map((user) => (
          <button
            key={user.email}
            onClick={() => void auth.login({ email: user.email, password: 'Str0ng!Pass' })}
          >
            Sign in as {user.name}
          </button>
        ))}
        <button onClick={auth.logout}>Sign out</button>
      </div>
    )
  }

  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  const { container } = render(
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <Probe />
      </AuthProvider>
    </QueryClientProvider>,
  )
  const view = within(container)

  return {
    view,
    sent,
    async signIn(user: User) {
      fireEvent.click(view.getByRole('button', { name: `Sign in as ${user.name}` }))
      await view.findByText(`user: ${user.name}`)
    },
    signOut() {
      fireEvent.click(view.getByRole('button', { name: 'Sign out' }))
    },
    /** A request from this tab, as any page would make it; returns the Authorization header it sent. */
    async request() {
      await act(() => apiClient.get('/api/tasks').catch(() => undefined))
      return sent.at(-1)
    },
  }
}

function backendWithAccounts() {
  return new FakeBackend().add(normalUser).add(adminUser).add(otherMember)
}

describe('per-tab sessions', () => {
  afterEach(() => {
    sessionStorage.clear()
    localStorage.clear()
  })

  it('a newly opened tab starts signed out while another tab is signed in', async () => {
    const backend = backendWithAccounts()
    const tabA = await openTab(backend, new TabStorage())
    await tabA.signIn(normalUser)

    const tabB = await openTab(backend, new TabStorage())

    expect(tabB.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(tabB.view.getByText('expired: false')).toBeInTheDocument()
    expect(tabA.view.getByText('user: Uma User')).toBeInTheDocument()
  })

  it('a User in one tab and an Admin in another, at the same time, each sending only its own token', async () => {
    const backend = backendWithAccounts()
    const tabA = await openTab(backend, new TabStorage())
    const tabB = await openTab(backend, new TabStorage())

    await tabA.signIn(normalUser)
    await tabB.signIn(adminUser)

    expect(tabA.view.getByText('user: Uma User')).toBeInTheDocument()
    expect(tabA.view.getByText('admin: false')).toBeInTheDocument()
    expect(tabB.view.getByText('user: Ada Admin')).toBeInTheDocument()
    expect(tabB.view.getByText('admin: true')).toBeInTheDocument()
    expect(await tabA.request()).toBe(`Bearer token-${normalUser.email}`)
    expect(await tabB.request()).toBe(`Bearer token-${adminUser.email}`)
    expect(tabA.sent).not.toContain(`Bearer token-${adminUser.email}`)
    expect(tabB.sent).not.toContain(`Bearer token-${normalUser.email}`)
    expect(localStorage.length).toBe(0)
  })

  it('a third tab signs in as another member without affecting the other two', async () => {
    const backend = backendWithAccounts()
    const tabA = await openTab(backend, new TabStorage())
    const tabB = await openTab(backend, new TabStorage())
    await tabA.signIn(normalUser)
    await tabB.signIn(adminUser)

    const tabC = await openTab(backend, new TabStorage())
    await tabC.signIn(otherMember)

    expect(tabA.view.getByText('user: Uma User')).toBeInTheDocument()
    expect(tabB.view.getByText('user: Ada Admin')).toBeInTheDocument()
    expect(tabC.view.getByText('user: Sam Member')).toBeInTheDocument()
    expect(await tabA.request()).toBe(`Bearer token-${normalUser.email}`)
    expect(await tabC.request()).toBe(`Bearer token-${otherMember.email}`)
  })

  it('signing out in one tab leaves the other tabs signed in', async () => {
    const backend = backendWithAccounts()
    const tabA = await openTab(backend, new TabStorage())
    const tabB = await openTab(backend, new TabStorage())
    await tabA.signIn(normalUser)
    await tabB.signIn(adminUser)

    tabA.signOut()

    expect(tabA.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(tabB.view.getByText('status: authenticated')).toBeInTheDocument()
    expect(await tabB.request()).toBe(`Bearer token-${adminUser.email}`)
  })

  it('switching account in one tab does not switch the other tab', async () => {
    const backend = backendWithAccounts()
    const tabA = await openTab(backend, new TabStorage())
    const tabB = await openTab(backend, new TabStorage())
    await tabA.signIn(normalUser)
    await tabB.signIn(normalUser)

    tabA.signOut()
    await tabA.signIn(adminUser)

    expect(tabA.view.getByText('user: Ada Admin')).toBeInTheDocument()
    expect(tabB.view.getByText('user: Uma User')).toBeInTheDocument()
    expect(await tabB.request()).toBe(`Bearer token-${normalUser.email}`)
  })

  it('a session expiring in one tab leaves the other tabs signed in', async () => {
    const backend = new FakeBackend()
      .add(normalUser, new Date(Date.now() + 400).toISOString())
      .add(adminUser)
    const tabA = await openTab(backend, new TabStorage())
    const tabB = await openTab(backend, new TabStorage())
    await tabA.signIn(normalUser)
    await tabB.signIn(adminUser)

    expect(
      await tabA.view.findByText('status: anonymous', {}, { timeout: 2000 }),
    ).toBeInTheDocument()
    expect(tabA.view.getByText('expired: true')).toBeInTheDocument()
    expect(tabB.view.getByText('status: authenticated')).toBeInTheDocument()
    expect(tabB.view.getByText('expired: false')).toBeInTheDocument()
  })

  it('a 401 ends only the session of the tab that received it', async () => {
    const backend = backendWithAccounts()
    const tabA = await openTab(backend, new TabStorage())
    const tabB = await openTab(backend, new TabStorage())
    await tabA.signIn(normalUser)
    await tabB.signIn(adminUser)

    backend.reject(normalUser)
    await tabA.request()

    expect(tabA.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(tabA.view.getByText('expired: true')).toBeInTheDocument()
    expect(tabB.view.getByText('status: authenticated')).toBeInTheDocument()
  })

  it('a duplicated tab starts with a copy of the session, then each goes its own way', async () => {
    const backend = backendWithAccounts()
    const storageA = new TabStorage()
    const tabA = await openTab(backend, storageA)
    await tabA.signIn(normalUser)

    const tabB = await openTab(backend, new TabStorage(storageA))
    expect(await tabB.view.findByText('user: Uma User')).toBeInTheDocument()
    tabB.signOut()

    expect(tabB.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(tabA.view.getByText('user: Uma User')).toBeInTheDocument()
    expect(await tabA.request()).toBe(`Bearer token-${normalUser.email}`)
  })

  it('a reloaded tab keeps its own session', async () => {
    const backend = backendWithAccounts()
    const storage = new TabStorage()
    const before = await openTab(backend, storage)
    await before.signIn(adminUser)

    const reloaded = await openTab(backend, storage)

    expect(await reloaded.view.findByText('user: Ada Admin')).toBeInTheDocument()
  })
})

describe('per-tab sessions when the browser refuses sessionStorage', () => {
  afterEach(() => {
    sessionStorage.clear()
    localStorage.clear()
  })

  it("keeps each tab's session in its own memory: sign-in, /me, requests and sign-out", async () => {
    const backend = backendWithAccounts()
    const tabA = await openTab(backend, undefined)
    const tabB = await openTab(backend, undefined)

    await tabA.signIn(normalUser)
    await tabB.signIn(adminUser)

    expect(tabA.sent[0]).toBe(`Bearer token-${normalUser.email}`)
    expect(await tabA.request()).toBe(`Bearer token-${normalUser.email}`)
    expect(await tabB.request()).toBe(`Bearer token-${adminUser.email}`)
    tabA.signOut()
    expect(tabA.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(await tabA.request()).toBeUndefined()
    expect(tabB.view.getByText('user: Ada Admin')).toBeInTheDocument()
    expect(localStorage.length).toBe(0)
    expect(sessionStorage.length).toBe(0)
  })

  it('ends a memory-only session on 401 and on expiry', async () => {
    const backend = new FakeBackend()
      .add(normalUser)
      .add(adminUser, new Date(Date.now() + 400).toISOString())
    const tabA = await openTab(backend, undefined)
    const tabB = await openTab(backend, undefined)
    await tabA.signIn(normalUser)
    await tabB.signIn(adminUser)

    backend.reject(normalUser)
    await tabA.request()

    expect(tabA.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(
      await tabB.view.findByText('status: anonymous', {}, { timeout: 2000 }),
    ).toBeInTheDocument()
    expect(tabB.view.getByText('expired: true')).toBeInTheDocument()
    expect(localStorage.length).toBe(0)
  })

  it('a reloaded memory-only tab starts signed out', async () => {
    const backend = backendWithAccounts()
    const before = await openTab(backend, undefined)
    await before.signIn(normalUser)

    const reloaded = await openTab(backend, undefined)

    expect(reloaded.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(localStorage.getItem(SESSION_KEY)).toBeNull()
  })
})

describe('per-tab sessions when sessionStorage starts failing while signed in', () => {
  afterEach(() => {
    localStorage.clear()
  })

  it('signs the tab out, instead of sending requests without a token, when the session can no longer be read', async () => {
    const backend = backendWithAccounts()
    const storage = new FlakyTabStorage()
    const tab = await openTab(backend, storage)
    await tab.signIn(normalUser)

    storage.fail.read = true
    const sent = await tab.request()

    expect(sent).toBeUndefined()
    expect(tab.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(tab.view.getByText('expired: true')).toBeInTheDocument()
    storage.fail.read = false
    const reloaded = await openTab(backend, storage)
    expect(reloaded.view.getByText('status: anonymous')).toBeInTheDocument()
  })

  it('signs the tab out when the session can no longer be read in the same render that signed it in', async () => {
    const backend = backendWithAccounts()
    const storage = new FlakyTabStorage()
    // A page shown on sign-in reads the token in its effect, which runs before the AuthProvider's effects.
    const tab = await openTab(backend, storage, {
      onAuthChange: (auth, tokenStorage) => {
        if (auth.status === 'authenticated' && !storage.fail.read) {
          storage.fail.read = true
          tokenStorage.getStoredToken()
        }
      },
    })

    fireEvent.click(tab.view.getByRole('button', { name: `Sign in as ${normalUser.name}` }))

    expect(await tab.view.findByText('expired: true')).toBeInTheDocument()
    expect(tab.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(await tab.request()).toBeUndefined()
  })

  it('keeps a sign-out a sign-out when the storage then fails to read in the same render', async () => {
    const backend = backendWithAccounts()
    const storage = new FlakyTabStorage()
    let armed = false
    const tab = await openTab(backend, storage, {
      onAuthChange: (auth, tokenStorage) => {
        if (armed && auth.status === 'anonymous') {
          armed = false
          storage.fail.read = true
          tokenStorage.getStoredToken()
        }
      },
    })
    await tab.signIn(normalUser)
    armed = true

    tab.signOut()

    expect(storage.fail.read).toBe(true)
    expect(tab.view.getByText('status: anonymous')).toBeInTheDocument()
    // Signed out by the user, not expired: the failed read found no session to end.
    expect(tab.view.getByText('expired: false')).toBeInTheDocument()
  })

  it('signs out at once when the storage refuses every change, and removes the stored token once it works again', async () => {
    const backend = backendWithAccounts()
    const storage = new FlakyTabStorage()
    const tab = await openTab(backend, storage)
    await tab.signIn(normalUser)

    storage.fail.change = true
    tab.signOut()
    expect(tab.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(await tab.request()).toBeUndefined()
    // Not claimed as removed: the browser refused it.
    expect(storage.peek()).toContain(`token-${normalUser.email}`)

    storage.fail.change = false
    await tab.request()

    expect(storage.peek()).toBeNull()
    const reloaded = await openTab(backend, storage)
    expect(reloaded.view.getByText('status: anonymous')).toBeInTheDocument()
  })

  it('never brings back the previous account after switching account while the storage refused changes', async () => {
    const backend = backendWithAccounts()
    const storage = new FlakyTabStorage()
    const tab = await openTab(backend, storage)
    await tab.signIn(normalUser)

    storage.fail.change = true
    await tab.signIn(adminUser)
    expect(await tab.request()).toBe(`Bearer token-${adminUser.email}`)
    storage.fail.change = false
    await tab.request()

    expect(storage.peek()).toBeNull()
    const reloaded = await openTab(backend, storage)
    expect(reloaded.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(reloaded.view.queryByText(`user: ${normalUser.name}`)).not.toBeInTheDocument()
  })

  it('a 401 for a request sent while signed out still changes nothing', async () => {
    const tab = await openTab(backendWithAccounts(), new FlakyTabStorage())

    expect(await tab.request()).toBeUndefined()

    expect(tab.view.getByText('status: anonymous')).toBeInTheDocument()
    expect(tab.view.getByText('expired: false')).toBeInTheDocument()
  })
})
