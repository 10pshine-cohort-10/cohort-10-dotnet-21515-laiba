import type { Role } from './user'

/** `ProfileDto`: the signed-in user's own profile from `GET /api/profile`. */
export interface Profile {
  id: string
  name: string
  email: string
  role: Role
  bio: string | null
  phoneNumber: string | null
  /** Relative to the API's base URL; `null` when there is no picture. */
  avatarUrl: string | null
  /** UTC timestamp; `null` for accounts created before it was recorded. */
  createdAtUtc: string | null
}

/** Body of `PUT /api/profile`: the fields a user may edit themselves. */
export interface UpdateProfileRequest {
  name: string
  bio: string | null
  phoneNumber: string | null
}

/** Body of `POST /api/profile/password`, which answers with a new token (every other session ends). */
export interface ChangePasswordRequest {
  currentPassword: string
  newPassword: string
}

/** Body of `POST /api/profile/email`: a confirmation link goes to `newEmail`. */
export interface ChangeEmailRequest {
  newEmail: string
  currentPassword: string
}
