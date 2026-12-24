export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  name: string
  email: string
  password: string
}

/** `POST /api/auth/login` returns only the token; the profile comes from `GET /api/users/me`. */
export interface LoginResponse {
  accessToken: string
  tokenType: string
  expiresAtUtc: string
}

/** Body of `POST /api/auth/forgot-password`. The answer is the same whether or not the email is registered. */
export interface ForgotPasswordRequest {
  email: string
}

/** Body of `POST /api/auth/reset-password`, with the values from the emailed link. */
export interface ResetPasswordRequest {
  userId: string
  token: string
  newPassword: string
}

/** Body of `POST /api/auth/confirm-email-change`, with the values from the emailed link. */
export interface ConfirmEmailChangeRequest {
  userId: string
  newEmail: string
  token: string
}
