import { ROLES, type Role, type UserQuery } from '../../types/user'
import { parsePage } from '../tasks/taskSearchParams'

export const USERS_PAGE_SIZE = 20

/** The backend's UserConstraints.SearchMaxLength. */
export const SEARCH_MAX_LENGTH = 100

function isRole(value: string | null): value is Role {
  return ROLES.some((role) => role === value)
}

/** Reads a user list's query from the URL, ignoring anything the backend would reject. */
export function parseUserQuery(params: URLSearchParams): UserQuery {
  const role = params.get('role')
  const search = (params.get('search') ?? '').trim().slice(0, SEARCH_MAX_LENGTH)
  return {
    // The same page rule as the task list: the backend validates both with PaginationQuery.
    page: parsePage(params.get('page')),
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
