import {
  TASK_PRIORITIES,
  TASK_STATUSES,
  type TaskPriority,
  type TaskQuery,
  type TaskStatus,
} from '../../types/task'

export const DEFAULT_PAGE_SIZE = 20
export const SEARCH_MAX_LENGTH = 200

// The backend's PaginationQuery.MaxPage (int.MaxValue / MaxPageSize), for every paged list.
export const MAX_PAGE = 21_474_836
const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export type TaskFilterName = 'status' | 'priority' | 'categoryId'

function isOneOf<T extends string>(values: readonly T[], value: string | null): value is T {
  return value !== null && (values as readonly string[]).includes(value)
}

/** A page number from the URL, or 1 when the backend would reject it (not a whole number, or out of range). */
export function parsePage(value: string | null): number {
  const page = Number(value)
  return Number.isInteger(page) && page >= 1 && page <= MAX_PAGE ? page : 1
}

/**
 * Reads the task list query from the URL. Anything the backend would reject (an unknown status, a malformed
 * id, page 0) is ignored, so a hand-edited or stale link still shows a list instead of an error.
 */
export function parseTaskQuery(params: URLSearchParams): TaskQuery {
  const status = params.get('status')
  const priority = params.get('priority')
  const categoryId = params.get('categoryId')
  const search = params.get('search')?.trim().slice(0, SEARCH_MAX_LENGTH)

  return {
    page: parsePage(params.get('page')),
    pageSize: DEFAULT_PAGE_SIZE,
    ...(search ? { search } : {}),
    ...(isOneOf<TaskStatus>(TASK_STATUSES, status) ? { status } : {}),
    ...(isOneOf<TaskPriority>(TASK_PRIORITIES, priority) ? { priority } : {}),
    ...(categoryId && GUID_PATTERN.test(categoryId) ? { categoryId } : {}),
  }
}

/** Writes the query back as URL parameters, leaving out defaults so links stay short. */
export function toSearchParams(query: TaskQuery): URLSearchParams {
  const params = new URLSearchParams()
  if (query.search) params.set('search', query.search)
  if (query.status) params.set('status', query.status)
  if (query.priority) params.set('priority', query.priority)
  if (query.categoryId) params.set('categoryId', query.categoryId)
  if (query.page > 1) params.set('page', String(query.page))
  return params
}

/** Applies one change to the query. Changing a filter or the search returns to page 1. */
export function updateTaskQuery(
  query: TaskQuery,
  change:
    | { filter: TaskFilterName; value: string }
    | { search: string }
    | { page: number }
    | { clear: true },
): TaskQuery {
  let next: TaskQuery
  if ('clear' in change) {
    next = { page: 1, pageSize: query.pageSize }
  } else if ('page' in change) {
    next = { ...query, page: change.page }
  } else if ('search' in change) {
    next = { ...query, page: 1, search: change.search }
  } else {
    next = { ...query, page: 1, [change.filter]: change.value }
  }

  // Round-trip through the URL format: drops empty values and anything invalid, exactly as a link would.
  return parseTaskQuery(toSearchParams(next))
}

export function hasActiveFilters(query: TaskQuery): boolean {
  return Boolean(query.search || query.status || query.priority || query.categoryId)
}
