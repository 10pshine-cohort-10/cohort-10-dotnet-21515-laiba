import type { TaskQuery } from '../../types/task'
import type { UserQuery } from '../../types/user'

/** Every query key the tasks feature uses, so invalidation always matches what was cached. */
export const taskKeys = {
  all: ['tasks'] as const,
  lists: () => [...taskKeys.all, 'list'] as const,
  list: (query: TaskQuery) => [...taskKeys.lists(), query] as const,
  // Under lists(), so every change that refreshes the lists refreshes the overview too.
  overview: () => [...taskKeys.lists(), 'overview'] as const,
  details: () => [...taskKeys.all, 'detail'] as const,
  detail: (id: string) => [...taskKeys.details(), id] as const,
}

export const categoryKeys = {
  all: ['categories'] as const,
}

export const userKeys = {
  all: ['users'] as const,
  assignable: () => [...userKeys.all, 'assignable'] as const,
  list: (query: UserQuery) => [...userKeys.all, 'list', query] as const,
}
