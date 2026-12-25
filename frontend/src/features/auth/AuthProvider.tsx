import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { setUnauthorizedHandler } from '../../api/client'
import { ApiError, toApiError } from '../../api/errors'
import {
  clearStoredToken,
  delayUntil,
  getStoredToken,
  setStorageLostHandler,
  storeToken,
  tidyStoredSession,
  type StoredToken,
} from '../../api/tokenStorage'
import { AuthContext, type AuthContextValue, type AuthStatus } from '../../hooks/authContext'
import type { LoginRequest, LoginResponse, RegisterRequest } from '../../types/auth'
import type { User } from '../../types/user'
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
  // Counts sign-in attempts (login and registration): a newer attempt, or signing out, makes an older one stale,
  // and a stale attempt never stores its token or profile.
  const authOperation = useRef(0)
  // Counts sessions: it changes whenever this tab's session ends or another one starts, so a response to a
  // request made for an earlier session can never end the current one.
  const sessionGeneration = useRef(0)
  // Whether this tab has a session, for the storage-lost handler below. Set together with every change of the
  // session, not in an effect: until effects run, a ref synced in one would still describe the previous
  // session, and the storage can fail in that time (for example, in a page's effect during the same render).
  const hasSession = useRef(session !== null)

  const endSession = useCallback(
    (reason: Exclude<EndReason, null>) => {
      sessionGeneration.current += 1
      hasSession.current = false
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
      const generation = sessionGeneration.current
      try {
        return await fetchCurrentUser()
      } catch (error) {
        // 404: the account behind a still-valid token no longer exists. Only if this request was made for the
        // current session: a late answer about an earlier account must not end the account signed in since.
        if (
          error instanceof ApiError &&
          error.status === 404 &&
          generation === sessionGeneration.current
        ) {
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

  // When this tab's storage stops being readable the token is gone: requests would go out without it, so the
  // tab must not keep looking signed in. Only a session that exists can end.
  useEffect(() => {
    setStorageLostHandler(() => {
      if (hasSession.current) {
        endSession('expired')
      }
    })
    return () => setStorageLostHandler(null)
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

  /** Starts a sign-in attempt, making every earlier one stale; returns a check that it is still current. */
  const startAuthOperation = useCallback(() => {
    authOperation.current += 1
    const operation = authOperation.current
    return () => operation === authOperation.current
  }, [])

  /** Makes this tab's session the given account's, after dropping everything cached for the previous one. */
  const startSession = useCallback(
    (token: LoginResponse, user: User) => {
      sessionGeneration.current += 1
      // Signing in as another account without signing out first must not show the previous account's data.
      // Clearing also cancels the previous account's requests still running, so none of them can fill the
      // cache again.
      queryClient.clear()
      storeToken(token.accessToken, token.expiresAtUtc)
      queryClient.setQueryData(authKeys.me, user)
      setEndReason(null)
      hasSession.current = true
      setSession({ accessToken: token.accessToken, expiresAt: Date.parse(token.expiresAtUtc) })
    },
    [queryClient],
  )

  /**
   * Signs in for the attempt `isCurrent` belongs to. A stale attempt (a newer one started, or the user signed
   * out) resolves without changing anything.
   */
  const signIn = useCallback(
    async (request: LoginRequest, isCurrent: () => boolean) => {
      const token = await loginRequest(request)
      if (!isCurrent()) {
        return
      }
      // Load the profile with the new token before storing it, so a sign-in whose profile fails to load leaves
      // nothing behind.
      const user = await fetchUserForToken(token.accessToken)
      if (!isCurrent()) {
        return
      }
      startSession(token, user)
    },
    [startSession],
  )

  const login = useCallback(
    (request: LoginRequest) => signIn(request, startAuthOperation()),
    [signIn, startAuthOperation],
  )

  const register = useCallback(
    async (request: RegisterRequest) => {
      const isCurrent = startAuthOperation()
      await registerRequest(request)
      // Signed out, or another attempt started, while the account was being created: do not sign in.
      if (!isCurrent()) {
        return
      }
      try {
        await signIn({ email: request.email, password: request.password }, isCurrent)
      } catch (error) {
        // The account exists now; submitting the form again would only report a duplicate email.
        const cause = toApiError(error)
        throw new ApiError({
          status: cause.status,
          message: `Your account was created, but signing in failed: ${cause.message} Go to the sign-in page to continue.`,
        })
      }
    },
    [signIn, startAuthOperation],
  )

  const logout = useCallback(() => {
    // A sign-in still running must not sign this tab back in.
    authOperation.current += 1
    endSession('signedOut')
  }, [endSession])

  const renewSession = useCallback(
    (token: LoginResponse) => {
      storeToken(token.accessToken, token.expiresAtUtc)
      hasSession.current = true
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
