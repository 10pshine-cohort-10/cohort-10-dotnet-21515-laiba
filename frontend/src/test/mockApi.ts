import type { AxiosResponse } from 'axios'
import { apiClient } from '../api/client'
import type { Category } from '../types/category'
import type { UserSummary } from '../types/user'
import { normalUser } from './renderWithProviders'

export const categories: Category[] = [
  { id: 'c0000000-0000-4000-8000-000000000001', name: 'Work' },
  { id: 'c0000000-0000-4000-8000-000000000002', name: 'Study' },
]

export const assignableUsers: UserSummary[] = [
  normalUser,
  {
    id: 'b0000000-0000-4000-8000-000000000003',
    name: 'Sam Second',
    email: 'sam@example.com',
    role: 'User',
  },
]

export function ok<T>(data: T): AxiosResponse<T> {
  return { data } as AxiosResponse<T>
}

/**
 * Stubs `apiClient.get`: categories and assignable users always answer; `handlers` answer the other URLs
 * (by exact URL), and anything else fails the test.
 */
export function mockGet(handlers: Record<string, () => unknown> = {}) {
  return vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
    if (url === '/api/categories') {
      return ok(categories)
    }
    if (url === '/api/users') {
      return ok({ items: assignableUsers, page: 1, pageSize: 100, totalCount: 2, totalPages: 1 })
    }
    const handler = handlers[url]
    if (!handler) {
      throw new Error(`Unexpected GET ${url}`)
    }
    return ok(handler())
  })
}
