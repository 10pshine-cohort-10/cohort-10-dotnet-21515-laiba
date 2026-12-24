import { ROLES, type Role, type UserQuery } from '../../types/user'

export const USERS_PAGE_SIZE = 20

/** The backend's UserConstraints.SearchMaxLength. */
export const SEARCH_MAX_LENGTH = 100

function isRole(value: string | null): value is Role {
  return ROLES.some((role) => role === value)
}

/** Reads a user list's query from the URL, ignoring anything the backend would reject. */
export function parseUserQuery(params: URLSearchParams): UserQuery {
  const page = Number(params.get('page'))
  const role = params.get('role')
  const search = (params.get('search') ?? '').trim().slice(0, SEARCH_MAX_LENGTH)
  return {
    page: Number.isInteger(page) && page >= 1 ? page : 1,
    pageSize: USERS_PAGE_SIZE,
    ...(isRole(role) ? { role } : {}),
    ...(search ? { search } : {}),
  }
}

export function toUserSearchParams(query: UserQuery): URLSearchParams {
  const params = new URLSearchParams()
  if (query.search) params.set('search', query.search)
  if (query.role) params.set('role', query.role)
  if (query.page > 1) params.set('page', String(query.page))
  return params
}

/** Turns the role select's value into a role filter ("" means every role). */
export function roleFilter(value: string): Role | undefined {
  return isRole(value) ? value : undefined
}
