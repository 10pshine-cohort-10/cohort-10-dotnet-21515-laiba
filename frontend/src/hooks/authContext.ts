import { createContext } from 'react'
import type { LoginRequest, LoginResponse, RegisterRequest } from '../types/auth'
import type { User } from '../types/user'

/**
 * - `loading`: a stored token exists and the profile is being fetched.
 * - `error`: the profile could not be loaded for a reason other than an ended session (e.g. server down).
 */
export type AuthStatus = 'loading' | 'authenticated' | 'anonymous' | 'error'

export interface AuthContextValue {
  status: AuthStatus
  user: User | null
  isAdmin: boolean
  /** True after a session ended on its own (token expired or rejected), until the next sign-in. */
  sessionExpired: boolean
  /** True after the user chose to sign out, until the next sign-in. */
  signedOut: boolean
  login: (request: LoginRequest) => Promise<void>
  register: (request: RegisterRequest) => Promise<void>
  logout: () => void
  /**
   * Replaces the stored token with a new one for the same user, such as the token a password change returns
   * (the change ends every earlier session), and reloads the profile.
   */
  renewSession: (token: LoginResponse) => void
  retry: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)
