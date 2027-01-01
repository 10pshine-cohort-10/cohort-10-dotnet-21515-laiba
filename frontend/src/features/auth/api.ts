import { apiClient } from '../../api/client'
import type {
  ConfirmEmailChangeRequest,
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  ResetPasswordRequest,
} from '../../types/auth'
import type { User } from '../../types/user'

export const authKeys = {
  me: ['auth', 'me'] as const,
}

export async function loginRequest(request: LoginRequest): Promise<LoginResponse> {
  const { data } = await apiClient.post<LoginResponse>('/api/auth/login', request)
  return data
}

export async function registerRequest(request: RegisterRequest): Promise<User> {
  const { data } = await apiClient.post<User>('/api/auth/register', request)
  return data
}

export async function fetchCurrentUser(): Promise<User> {
  const { data } = await apiClient.get<User>('/api/users/me')
  return data
}

/** The account a token belongs to, sent with that token rather than the stored one: used before storing it. */
export async function fetchUserForToken(accessToken: string): Promise<User> {
  const { data } = await apiClient.get<User>('/api/users/me', {
    headers: { Authorization: `Bearer ${accessToken}` },
  })
  return data
}

export async function forgotPasswordRequest(request: ForgotPasswordRequest): Promise<void> {
  await apiClient.post('/api/auth/forgot-password', request)
}

export async function resetPasswordRequest(request: ResetPasswordRequest): Promise<void> {
  await apiClient.post('/api/auth/reset-password', request)
}

export async function confirmEmailChangeRequest(request: ConfirmEmailChangeRequest): Promise<void> {
  await apiClient.post('/api/auth/confirm-email-change', request)
}
