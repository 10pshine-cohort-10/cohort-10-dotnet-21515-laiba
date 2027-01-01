export const ROLES = ['Admin', 'User'] as const

export type Role = (typeof ROLES)[number]

/** `UserDto`: the signed-in user from `GET /api/users/me`. `avatarUrl` is relative to the API's base URL. */
export interface User {
  id: string
  name: string
  email: string
  role: Role
  avatarUrl?: string | null
}

/** `UserSummaryDto`: an entry of the Admin-only `GET /api/users` list. */
export type UserSummary = User

/**
 * Query of the Admin-only `GET /api/users`; leave `role` out to list every account, and `search` out to
 * skip the name and email filter.
 */
export interface UserQuery {
  page: number
  pageSize: number
  role?: Role
  search?: string
}

/** Body of the Admin-only `PUT /api/users/{id}/role`. */
export interface ChangeRoleRequest {
  role: Role
}
