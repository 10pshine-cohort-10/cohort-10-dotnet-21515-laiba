import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, screen } from '@testing-library/react'
import {
  AxiosError,
  type AxiosAdapter,
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from 'axios'
import { useState } from 'react'
import { apiClient } from '../../api/client'
import { getStoredToken, storeToken } from '../../api/tokenStorage'
import { useAuth } from '../../hooks/useAuth'
import { adminUser, normalUser } from '../../test/renderWithProviders'
import type { User } from '../../types/user'
import { AuthProvider } from './AuthProvider'

const FAR_FUTURE = '2999-01-01T00:00:00Z'
const SESSION_KEY = 'authSession'

function storedToken(): string | null {
  return getStoredToken()?.accessToken ?? null
}

function loginResponse(accessToken: string) {
  return () => ({ accessToken, tokenType: 'Bearer', expiresAtUtc: FAR_FUTURE })
}

type Handler = (config: InternalAxiosRequestConfig) => unknown

/** Routes requests by "METHOD url" through the real client and its interceptors; only the network is fake. */
function serve(routes: Record<string, Handler>) {
  const adapter: AxiosAdapter = async (config) => {
    const handler = routes[`${config.method?.toUpperCase()} ${config.url}`]
    if (!handler) {
      throw new Error(`Unexpected ${config.method} ${config.url}`)
    }
    const data = await handler(config)
    return { data, status: 200, statusText: 'OK', headers: {}, config } as AxiosResponse
  }
  apiClient.defaults.adapter = adapter
}

function fail(
  config: InternalAxiosRequestConfig,
  status: number,
  headers: Record<string, string> = {},
): never {
  throw new AxiosError('Request failed', 'ERR_BAD_REQUEST', config, null, {
    status,
    statusText: '',
    data: { status, detail: status === 401 ? 'Invalid email or password.' : `Status ${status}` },
    headers,
    config,
  })
}

function profile(user: User): Handler {
  return () => user
}

/** A promise the test settles when it chooses, to hold a request in flight. */
function gate() {
  let open = () => {}
  const opened = new Promise<void>((resolve) => {
    open = resolve
  })
  return { opened, open }
}

/** The profile of whichever account the request's token belongs to. */
function profilesByToken(users: Record<string, User>): Handler {
  return (config) => {
    const token = String(config.headers.Authorization).replace('Bearer ', '')
    const user = users[token]
    return user ?? fail(config, 401)
  }
}

/** Lets every pending request and state update finish. */
async function settle() {
  await act(() => new Promise((resolve) => setTimeout(resolve, 20)))
}

/** Shows the auth state and offers its actions, the way the app's pages use them. */
function Probe() {
  const auth = useAuth()
  const [error, setError] = useState('')
  const attempt = (action: () => Promise<void>) => () => {
    setError('')
    action().catch((caught: Error) => setError(caught.message))
  }
  return (
    <div>
      <p>status: {auth.status}</p>
      <p>user: {auth.user?.name ?? 'none'}</p>
      <p>expired: {String(auth.sessionExpired)}</p>
      <p>signed out: {String(auth.signedOut)}</p>
      {error && <p role="alert">{error}</p>}
      <button
        onClick={attempt(() => auth.login({ email: 'uma@example.com', password: 'Str0ng!Pass' }))}
      >
        Sign in
      </button>
      <button
        onClick={attempt(() =>
          auth.register({ name: 'Uma', email: 'uma@example.com', password: 'Str0ng!Pass' }),
        )}
      >
        Register
      </button>
      <button onClick={auth.logout}>Sign out</button>
    </div>
  )
}

function renderProvider() {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  render(
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <Probe />
      </AuthProvider>
    </QueryClientProvider>,
  )
  return queryClient
}

const originalAdapter = apiClient.defaults.adapter

describe('AuthProvider', () => {
  afterEach(() => {
    apiClient.defaults.adapter = originalAdapter
    sessionStorage.clear()
    localStorage.clear()
  })

  it('restores a stored session by loading the profile with the stored token', async () => {
    storeToken('token-1', FAR_FUTURE)
    let sent: unknown
    serve({
      'GET /api/users/me': (config) => {
        sent = config.headers.Authorization
        return normalUser
      },
    })
    renderProvider()

    expect(screen.getByText('status: loading')).toBeInTheDocument()
    expect(await screen.findByText('status: authenticated')).toBeInTheDocument()
    expect(screen.getByText('user: Uma User')).toBeInTheDocument()
    expect(sent).toBe('Bearer token-1')
  })

  it('starts signed out without a stored token, and discards an expired one', () => {
    storeToken('token-1', '2000-01-01T00:00:00Z')
    renderProvider()

    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull()
  })

  it('starts signed out, deleting the session earlier versions shared between tabs instead of adopting it', () => {
    localStorage.setItem(
      SESSION_KEY,
      JSON.stringify({ accessToken: 'shared', expiresAtUtc: FAR_FUTURE }),
    )
    localStorage.setItem('accessToken', 'shared')
    localStorage.setItem('accessTokenExpiresAtUtc', FAR_FUTURE)
    renderProvider()

    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(storedToken()).toBeNull()
    expect(localStorage.length).toBe(0)
  })

  it('signs in: loads the profile with the new token, then stores it', async () => {
    let sent: unknown
    serve({
      'POST /api/auth/login': loginResponse('token-1'),
      'GET /api/users/me': (config) => {
        sent = config.headers.Authorization
        // Other tabs only ever see a session whose profile has loaded.
        expect(storedToken()).toBeNull()
        return normalUser
      },
    })
    renderProvider()

    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByText('status: authenticated')).toBeInTheDocument()
    expect(screen.getByText('user: Uma User')).toBeInTheDocument()
    expect(screen.getByText('expired: false')).toBeInTheDocument()
    expect(sent).toBe('Bearer token-1')
    expect(storedToken()).toBe('token-1')
    expect(localStorage.length).toBe(0)
  })

  it('ignores storage changes made by other tabs', async () => {
    storeToken('token-1', FAR_FUTURE)
    serve({ 'GET /api/users/me': profile(normalUser) })
    renderProvider()
    await screen.findByText('status: authenticated')

    act(() => {
      localStorage.setItem(
        SESSION_KEY,
        JSON.stringify({ accessToken: 'other', expiresAtUtc: FAR_FUTURE }),
      )
      window.dispatchEvent(
        new StorageEvent('storage', { key: SESSION_KEY, storageArea: localStorage }),
      )
      window.dispatchEvent(new StorageEvent('storage', { key: null, storageArea: localStorage }))
    })

    expect(screen.getByText('status: authenticated')).toBeInTheDocument()
    expect(screen.getByText('user: Uma User')).toBeInTheDocument()
    expect(storedToken()).toBe('token-1')
  })

  it('stores nothing when the profile of a new sign-in fails to load', async () => {
    serve({
      'POST /api/auth/login': loginResponse('token-1'),
      'GET /api/users/me': (config) => fail(config, 500),
    })
    renderProvider()

    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Status 500')
    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(storedToken()).toBeNull()
  })

  it('reports rejected credentials without treating them as an ended session', async () => {
    serve({ 'POST /api/auth/login': (config) => fail(config, 401) })
    renderProvider()

    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password.')
    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(screen.getByText('expired: false')).toBeInTheDocument()
  })

  it('ends the session when an authenticated request is rejected with 401', async () => {
    storeToken('token-1', FAR_FUTURE)
    serve({
      'GET /api/users/me': profile(normalUser),
      'GET /api/tasks': (config) => fail(config, 401),
    })
    renderProvider()
    await screen.findByText('status: authenticated')

    await act(() => apiClient.get('/api/tasks').catch(() => undefined))

    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(screen.getByText('expired: true')).toBeInTheDocument()
    expect(storedToken()).toBeNull()
  })

  it('ignores a 401 for a request sent with a token that has since been replaced', async () => {
    storeToken('token-1', FAR_FUTURE)
    serve({
      'GET /api/users/me': profile(normalUser),
      'GET /api/tasks': (config) => {
        // While this request (sent with token-1) is in flight, the user signs in again.
        storeToken('token-2', FAR_FUTURE)
        return fail(config, 401)
      },
    })
    renderProvider()
    await screen.findByText('status: authenticated')

    await act(() => apiClient.get('/api/tasks').catch(() => undefined))

    expect(screen.getByText('status: authenticated')).toBeInTheDocument()
    expect(storedToken()).toBe('token-2')
  })

  it('ends the session when the token expires', async () => {
    storeToken('token-1', new Date(Date.now() + 300).toISOString())
    serve({ 'GET /api/users/me': profile(normalUser) })
    renderProvider()
    await screen.findByText('status: authenticated')

    expect(await screen.findByText('status: anonymous', {}, { timeout: 2000 })).toBeInTheDocument()
    expect(screen.getByText('expired: true')).toBeInTheDocument()
    expect(sessionStorage.getItem(SESSION_KEY)).toBeNull()
  })

  it('ends the session when the account behind the token no longer exists (404)', async () => {
    storeToken('token-1', FAR_FUTURE)
    serve({ 'GET /api/users/me': (config) => fail(config, 404) })
    renderProvider()

    expect(await screen.findByText('status: anonymous')).toBeInTheDocument()
    expect(storedToken()).toBeNull()
  })

  it('reports an error, keeping the token, when the profile fails to load for another reason', async () => {
    storeToken('token-1', FAR_FUTURE)
    serve({ 'GET /api/users/me': (config) => fail(config, 500) })
    renderProvider()

    expect(await screen.findByText('status: error')).toBeInTheDocument()
    expect(storedToken()).toBe('token-1')
  })

  it('signs out: forgets the token and every cached response', async () => {
    storeToken('token-1', FAR_FUTURE)
    serve({ 'GET /api/users/me': profile(normalUser) })
    const queryClient = renderProvider()
    await screen.findByText('status: authenticated')
    queryClient.setQueryData(['tasks', 'list'], { items: ['private'] })

    fireEvent.click(screen.getByRole('button', { name: 'Sign out' }))

    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(screen.getByText('signed out: true')).toBeInTheDocument()
    expect(screen.getByText('expired: false')).toBeInTheDocument()
    expect(queryClient.getQueryData(['tasks', 'list'])).toBeUndefined()
    expect(storedToken()).toBeNull()
  })

  it('a sign-in still running when the user signs out never signs the tab back in', async () => {
    const loginAnswer = gate()
    const profileRequests = vi.fn()
    serve({
      'POST /api/auth/login': async () => {
        await loginAnswer.opened
        return loginResponse('token-1')()
      },
      'GET /api/users/me': (config) => {
        profileRequests()
        return profile(normalUser)(config)
      },
    })
    renderProvider()
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    fireEvent.click(screen.getByRole('button', { name: 'Sign out' }))
    loginAnswer.open()
    await settle()

    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(screen.getByText('signed out: true')).toBeInTheDocument()
    expect(profileRequests).not.toHaveBeenCalled()
    expect(storedToken()).toBeNull()
  })

  it('an earlier sign-in that answers late never replaces a newer one', async () => {
    const firstAnswer = gate()
    let attempts = 0
    serve({
      'POST /api/auth/login': async () => {
        attempts += 1
        if (attempts === 1) {
          await firstAnswer.opened
          return loginResponse('token-a')()
        }
        return loginResponse('token-b')()
      },
      'GET /api/users/me': profilesByToken({ 'token-a': normalUser, 'token-b': adminUser }),
    })
    renderProvider()
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    expect(await screen.findByText('user: Ada Admin')).toBeInTheDocument()

    firstAnswer.open()
    await settle()

    expect(screen.getByText('user: Ada Admin')).toBeInTheDocument()
    expect(storedToken()).toBe('token-b')
  })

  it('a registration still running when the user signs out does not sign in afterwards', async () => {
    const registered = gate()
    const loginRequests = vi.fn()
    serve({
      'POST /api/auth/register': async () => {
        await registered.opened
        return normalUser
      },
      'POST /api/auth/login': () => {
        loginRequests()
        return loginResponse('token-1')()
      },
      'GET /api/users/me': profile(normalUser),
    })
    renderProvider()
    fireEvent.click(screen.getByRole('button', { name: 'Register' }))

    fireEvent.click(screen.getByRole('button', { name: 'Sign out' }))
    registered.open()
    await settle()

    expect(loginRequests).not.toHaveBeenCalled()
    expect(screen.getByText('status: anonymous')).toBeInTheDocument()
    expect(storedToken()).toBeNull()
  })

  it('a registration overtaken by a newer sign-in does not start its own sign-in', async () => {
    const registered = gate()
    const loginRequests = vi.fn()
    serve({
      'POST /api/auth/register': async () => {
        await registered.opened
        return normalUser
      },
      'POST /api/auth/login': () => {
        loginRequests()
        return loginResponse('token-b')()
      },
      'GET /api/users/me': profilesByToken({ 'token-b': adminUser }),
    })
    renderProvider()
    fireEvent.click(screen.getByRole('button', { name: 'Register' }))
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    expect(await screen.findByText('user: Ada Admin')).toBeInTheDocument()

    registered.open()
    await settle()

    expect(loginRequests).toHaveBeenCalledOnce()
    expect(screen.getByText('user: Ada Admin')).toBeInTheDocument()
    expect(storedToken()).toBe('token-b')
  })

  it("a late 404 for the previous account's profile does not end the account signed in since", async () => {
    storeToken('token-a', FAR_FUTURE)
    const previousProfile = gate()
    serve({
      'POST /api/auth/login': loginResponse('token-b'),
      'GET /api/users/me': async (config) => {
        if (config.headers.Authorization === 'Bearer token-a') {
          await previousProfile.opened
          return fail(config, 404)
        }
        return adminUser
      },
    })
    renderProvider()
    expect(screen.getByText('status: loading')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    expect(await screen.findByText('user: Ada Admin')).toBeInTheDocument()

    previousProfile.open()
    await settle()

    expect(screen.getByText('status: authenticated')).toBeInTheDocument()
    expect(screen.getByText('expired: false')).toBeInTheDocument()
    expect(storedToken()).toBe('token-b')
  })

  it("signing in as another account without signing out drops the previous account's cached data", async () => {
    storeToken('token-a', FAR_FUTURE)
    serve({
      'POST /api/auth/login': loginResponse('token-b'),
      'GET /api/users/me': profilesByToken({ 'token-a': normalUser, 'token-b': adminUser }),
    })
    const queryClient = renderProvider()
    expect(await screen.findByText('user: Uma User')).toBeInTheDocument()
    queryClient.setQueryData(['tasks', 'list'], { items: ['private to Uma'] })

    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByText('user: Ada Admin')).toBeInTheDocument()
    expect(queryClient.getQueryData(['tasks', 'list'])).toBeUndefined()
    expect(storedToken()).toBe('token-b')
  })

  it('says the account exists when registration succeeds but the automatic sign-in fails', async () => {
    serve({
      'POST /api/auth/register': () => normalUser,
      'POST /api/auth/login': (config) => fail(config, 429, { 'retry-after': '30' }),
    })
    renderProvider()

    fireEvent.click(screen.getByRole('button', { name: 'Register' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Your account was created, but signing in failed: Too many attempts. Try again in 30 seconds.',
    )
  })
})
