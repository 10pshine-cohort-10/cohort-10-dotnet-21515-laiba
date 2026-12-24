import { AxiosError, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios'
import { apiClient, setUnauthorizedHandler } from './client'
import { ApiError } from './errors'
import { getStoredToken, storeToken } from './tokenStorage'

function respondWith(status: number): AxiosAdapter {
  return (config: InternalAxiosRequestConfig) =>
    Promise.reject(
      new AxiosError('Request failed', 'ERR_BAD_REQUEST', config, null, {
        status,
        statusText: '',
        data: { status, detail: 'Invalid email or password.' },
        headers: {},
        config,
      }),
    )
}

describe('apiClient', () => {
  const onUnauthorized = vi.fn()

  beforeEach(() => {
    storeToken('token-1', '2999-01-01T00:00:00Z')
    setUnauthorizedHandler(onUnauthorized)
  })

  afterEach(() => {
    setUnauthorizedHandler(null)
    onUnauthorized.mockReset()
    sessionStorage.clear()
  })

  it('sends the stored token as a bearer token', async () => {
    let authorization: unknown
    const adapter: AxiosAdapter = async (config) => {
      authorization = config.headers.Authorization
      return { data: {}, status: 200, statusText: 'OK', headers: {}, config }
    }

    await apiClient.get('/api/users/me', { adapter })

    expect(authorization).toBe('Bearer token-1')
  })

  it('ends the session when an authenticated request returns 401', async () => {
    await expect(apiClient.get('/api/tasks', { adapter: respondWith(401) })).rejects.toBeInstanceOf(
      ApiError,
    )

    expect(onUnauthorized).toHaveBeenCalledOnce()
    expect(getStoredToken()).toBeNull()
  })

  it('keeps a token the request names itself instead of the stored one', async () => {
    let authorization: unknown
    const adapter: AxiosAdapter = async (config) => {
      authorization = config.headers.Authorization
      return { data: {}, status: 200, statusText: 'OK', headers: {}, config }
    }

    await apiClient.get('/api/users/me', { adapter, headers: { Authorization: 'Bearer token-2' } })

    expect(authorization).toBe('Bearer token-2')
  })

  it('does not end the stored session when a request sent with another token returns 401', async () => {
    const request = apiClient.get('/api/users/me', {
      adapter: respondWith(401),
      headers: { Authorization: 'Bearer token-2' },
    })

    await expect(request).rejects.toMatchObject({ status: 401 })
    expect(onUnauthorized).not.toHaveBeenCalled()
    expect(getStoredToken()?.accessToken).toBe('token-1')
  })

  it('does not call the unauthorized handler for a 401 to a request sent while signed out', async () => {
    sessionStorage.clear()

    const request = apiClient.get('/api/tasks', { adapter: respondWith(401) })

    await expect(request).rejects.toMatchObject({ status: 401 })
    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it('does not end the session when login itself returns 401', async () => {
    const request = apiClient.post('/api/auth/login', {}, { adapter: respondWith(401) })

    await expect(request).rejects.toMatchObject({
      status: 401,
      message: 'Invalid email or password.',
    })
    expect(onUnauthorized).not.toHaveBeenCalled()
    expect(getStoredToken()?.accessToken).toBe('token-1')
  })

  it('does not end the session on 403', async () => {
    await expect(
      apiClient.delete('/api/tasks/1', { adapter: respondWith(403) }),
    ).rejects.toMatchObject({
      status: 403,
    })

    expect(onUnauthorized).not.toHaveBeenCalled()
  })
})
