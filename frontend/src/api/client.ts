import axios, { type AxiosError } from 'axios'
import { toApiError } from './errors'
import { clearStoredToken, getStoredToken } from './tokenStorage'

/** The only axios instance in the app; every feature API module calls through it. */
export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL,
  headers: { 'Content-Type': 'application/json' },
})

// Login and register answer 401 for bad credentials; that is a form error, not an expired session.
const AUTH_ENDPOINT_PREFIX = '/api/auth/'

let unauthorizedHandler: (() => void) | null = null

/** Registers what to do when an authenticated request is rejected with 401 (the session has ended). */
export function setUnauthorizedHandler(handler: (() => void) | null): void {
  unauthorizedHandler = handler
}

function bearer(accessToken: string | undefined): string | undefined {
  return accessToken ? `Bearer ${accessToken}` : undefined
}

apiClient.interceptors.request.use((config) => {
  // A request that names its own token keeps it: signing in checks the new token before storing it.
  if (config.headers.Authorization) {
    return config
  }
  const authorization = bearer(getStoredToken()?.accessToken)
  if (authorization) {
    config.headers.Authorization = authorization
  }
  return config
})

apiClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    const isAuthEndpoint = error.config?.url?.startsWith(AUTH_ENDPOINT_PREFIX) ?? false
    if (error.response?.status === 401 && !isAuthEndpoint) {
      // Only a rejection of this tab's current session ends it. A request sent before the user signed in
      // again in this tab (with the previous token, or none) must not sign the new session out, and a request
      // sent while signed out has no session to end.
      const sentAuthorization = error.config?.headers?.Authorization ?? undefined
      const currentAuthorization = bearer(getStoredToken()?.accessToken)
      if (currentAuthorization !== undefined && sentAuthorization === currentAuthorization) {
        clearStoredToken()
        unauthorizedHandler?.()
      }
    }
    // Every query and mutation sees one error shape: ApiError.
    return Promise.reject(toApiError(error))
  },
)
