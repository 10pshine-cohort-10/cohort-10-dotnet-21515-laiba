import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { setUnauthorizedHandler } from '../../api/client'
import { ApiError, toApiError } from '../../api/errors'
import {
  clearStoredToken,
  delayUntil,
  getStoredToken,
  storeToken,
  tidyStoredSession,
  type StoredToken,
} from '../../api/tokenStorage'
import { AuthContext, type AuthContextValue, type AuthStatus } from '../../hooks/authContext'
import type { LoginRequest, LoginResponse, RegisterRequest } from '../../types/auth'
import { authKeys, fetchCurrentUser, fetchUserForToken, loginRequest, registerRequest } from './api'

/** Why the last session ended: the user signed out, or it ended on its own (expired or rejected). */
type EndReason = 'signedOut' | 'expired' | null

function readInitialSession(): StoredToken | null {
  tidyStoredSession()
  return getStoredToken()
}

/**
 * Owns this tab's session: its token, the signed-in user's profile and when the session ends. The profile
 * comes from `GET /api/users/me`, because login returns only the token. Each browser tab has its own session,
 * so different tabs can be signed in as different users, and nothing here listens to other tabs.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [session, setSession] = useState<StoredToken | null>(readInitialSession)
  const [endReason, setEndReason] = useState<EndReason>(null)

  const endSession = useCallback(
    (reason: Exclude<EndReason, null>) => {
      clearStoredToken()
      setSession(null)
      setEndReason(reason)
      // Drop every cached response so the next user never sees the previous user's data.
      queryClient.clear()
    },
    [queryClient],
  )

  const currentUser = useQuery({
    queryKey: authKeys.me,
    queryFn: async () => {
      try {
        return await fetchCurrentUser()
      } catch (error) {
        // 404: the account behind a still-valid token no longer exists.
        if (error instanceof ApiError && error.status === 404) {
          endSession('expired')
        }
        throw error
      }
    },
    enabled: session !== null,
    staleTime: Infinity,
  })

  // A 401 on any authenticated request means the backend no longer accepts the token.
  useEffect(() => {
    setUnauthorizedHandler(() => endSession('expired'))
    return () => setUnauthorizedHandler(null)
  }, [endSession])

  // The backend allows no clock skew, so end the session the moment the token expires.
  const expiresAt = session?.expiresAt ?? null
  useEffect(() => {
    if (expiresAt === null) {
      return
    }
    const timer = window.setTimeout(() => endSession('expired'), delayUntil(expiresAt))
    return () => window.clearTimeout(timer)
  }, [expiresAt, endSession])

  const login = useCallback(
    async (request: LoginRequest) => {
      const token = await loginRequest(request)
      // Load the profile with the new token before storing it, so a sign-in whose profile fails to load leaves
      // nothing behind.
      const user = await fetchUserForToken(token.accessToken)
      storeToken(token.accessToken, token.expiresAtUtc)
      queryClient.setQueryData(authKeys.me, user)
      setEndReason(null)
      setSession({ accessToken: token.accessToken, expiresAt: Date.parse(token.expiresAtUtc) })
    },
    [queryClient],
  )

  const register = useCallback(
    async (request: RegisterRequest) => {
      await registerRequest(request)
      try {
        await login({ email: request.email, password: request.password })
      } catch (error) {
        // The account exists now; submitting the form again would only report a duplicate email.
        const cause = toApiError(error)
        throw new ApiError({
          status: cause.status,
          message: `Your account was created, but signing in failed: ${cause.message} Go to the sign-in page to continue.`,
        })
      }
    },
    [login],
  )

  const logout = useCallback(() => endSession('signedOut'), [endSession])

  const renewSession = useCallback(
    (token: LoginResponse) => {
      storeToken(token.accessToken, token.expiresAtUtc)
      setSession({ accessToken: token.accessToken, expiresAt: Date.parse(token.expiresAtUtc) })
      void queryClient.invalidateQueries({ queryKey: authKeys.me })
    },
    [queryClient],
  )

  const value = useMemo<AuthContextValue>(() => {
    const user = session !== null ? (currentUser.data ?? null) : null
    let status: AuthStatus
    if (session === null) {
      status = 'anonymous'
    } else if (user) {
      status = 'authenticated'
    } else if (currentUser.isError) {
      status = 'error'
    } else {
      status = 'loading'
    }

    return {
      status,
      user,
      isAdmin: user?.role === 'Admin',
      sessionExpired: endReason === 'expired',
      signedOut: endReason === 'signedOut',
      login,
      register,
      logout,
      renewSession,
      retry: () => void currentUser.refetch(),
    }
  }, [session, currentUser, endReason, login, register, logout, renewSession])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
