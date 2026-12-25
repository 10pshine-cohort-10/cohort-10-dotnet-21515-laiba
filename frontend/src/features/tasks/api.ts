import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiClient } from '../../api/client'
import { ApiError } from '../../api/errors'
import type { PagedResult } from '../../types/api'
import type { Category } from '../../types/category'
import type { SaveTaskRequest, Task, TaskQuery, TaskStatus } from '../../types/task'
import type { UserQuery, UserSummary } from '../../types/user'
import { categoryKeys, taskKeys, userKeys } from './queryKeys'

/** The backend's maximum page size; lists loaded in full are read in pages of this size. */
export const MAX_PAGE_SIZE = 100

/**
 * The overview reads at most this many pages of {@link MAX_PAGE_SIZE} tasks (1,000 tasks). The backend has no
 * statistics endpoint, so the figures are worked out from the tasks themselves.
 */
export const OVERVIEW_MAX_PAGES = 10

/**
 * The assignee list reads at most this many pages of {@link MAX_PAGE_SIZE} accounts (1,000 accounts): enough
 * for every member of a team this size, while never sending an unbounded number of requests.
 */
export const ASSIGNABLE_MAX_PAGES = 10

/**
 * The accounts that can be assigned tasks (role User, the backend's rule for an assignee), for the assignee
 * select and the team workload. Both use this one list, so they always cover the same accounts.
 */
export interface AssignableUsers {
  /** The accounts that loaded. */
  items: UserSummary[]
  /** All assignable accounts; more than `items.length` when the limit was reached or a page failed. */
  totalCount: number
  /**
   * False when a page after the first failed to load: `items` holds the pages that did load, so some accounts
   * are missing. (When the first page fails, nothing is usable and the request fails as a whole.)
   */
  complete: boolean
}

/** Every task the signed-in user can see (up to the limit), for the dashboards' figures. */
export interface TaskOverview {
  tasks: Task[]
  /** All tasks the user can see; more than `tasks.length` when the limit was reached. */
  totalCount: number
}

// ---- Requests -------------------------------------------------------------------------------------------

async function fetchTasks(query: TaskQuery): Promise<PagedResult<Task>> {
  const { data } = await apiClient.get<PagedResult<Task>>('/api/tasks', { params: query })
  return data
}

interface LoadedPages<T> {
  /** The items of every page that loaded, in page order. */
  items: T[]
  totalCount: number
  /** Why pages after the first failed; empty when every page loaded. */
  failures: unknown[]
}

/**
 * Reads a list page by page, up to `maxPages` pages, once each: the first page says how many there are, and
 * the rest are read together. A later page that fails does not discard the pages that loaded; the caller
 * decides whether a partial list is usable. A failed first page fails the whole read.
 */
async function fetchPages<T>(
  page: (number: number) => Promise<PagedResult<T>>,
  maxPages: number,
): Promise<LoadedPages<T>> {
  const first = await page(1)
  const pageCount = Math.min(first.totalPages, maxPages)
  const rest = await Promise.allSettled(
    Array.from({ length: Math.max(pageCount - 1, 0) }, (_, index) => page(index + 2)),
  )
  const loaded = [first]
  const failures: unknown[] = []
  for (const result of rest) {
    if (result.status === 'fulfilled') {
      loaded.push(result.value)
    } else {
      failures.push(result.reason)
    }
  }
  return {
    items: loaded.flatMap((result) => result.items),
    totalCount: first.totalCount,
    failures,
  }
}

async function fetchTaskOverview(): Promise<TaskOverview> {
  const { items, totalCount, failures } = await fetchPages(
    (number) => fetchTasks({ page: number, pageSize: MAX_PAGE_SIZE }),
    OVERVIEW_MAX_PAGES,
  )
  // The figures would be wrong with tasks missing from the middle, so the overview is all or nothing.
  if (failures.length > 0) {
    throw failures[0]
  }
  return { tasks: items, totalCount }
}

async function fetchTask(id: string): Promise<Task> {
  const { data } = await apiClient.get<Task>(`/api/tasks/${encodeURIComponent(id)}`)
  return data
}

async function fetchCategories(): Promise<Category[]> {
  const { data } = await apiClient.get<Category[]>('/api/categories')
  return data
}

async function fetchAssignableUsers(): Promise<AssignableUsers> {
  // role=User is exactly the set of accounts the backend accepts as an assignee.
  const { items, totalCount, failures } = await fetchPages(
    (number) => fetchUsers({ role: 'User', page: number, pageSize: MAX_PAGE_SIZE }),
    ASSIGNABLE_MAX_PAGES,
  )
  // An account registered while the pages were read can shift another onto the next page: list each once.
  const unique = [...new Map(items.map((user) => [user.id, user])).values()]
  // A partial list still lets an Admin assign the accounts that loaded; its users say it is incomplete.
  return { items: unique, totalCount, complete: failures.length === 0 }
}

async function fetchUsers(query: UserQuery): Promise<PagedResult<UserSummary>> {
  const { data } = await apiClient.get<PagedResult<UserSummary>>('/api/users', { params: query })
  return data
}

async function createTask(request: SaveTaskRequest): Promise<Task> {
  const { data } = await apiClient.post<Task>('/api/tasks', request)
  return data
}

async function updateTask({
  id,
  request,
}: {
  id: string
  request: SaveTaskRequest
}): Promise<Task> {
  const { data } = await apiClient.put<Task>(`/api/tasks/${encodeURIComponent(id)}`, request)
  return data
}

async function updateTaskStatus({ id, status }: { id: string; status: TaskStatus }): Promise<Task> {
  const { data } = await apiClient.patch<Task>(`/api/tasks/${encodeURIComponent(id)}/status`, {
    status,
  })
  return data
}

async function deleteTask(id: string): Promise<void> {
  await apiClient.delete(`/api/tasks/${encodeURIComponent(id)}`)
}

// ---- Queries --------------------------------------------------------------------------------------------

export function useTasks(query: TaskQuery) {
  return useQuery({
    queryKey: taskKeys.list(query),
    queryFn: () => fetchTasks(query),
    // Keep showing the current page while the next page or filter result loads.
    placeholderData: keepPreviousData,
  })
}

/**
 * The tasks behind the dashboards. The backend scopes them: everything for an Admin, only their own tasks
 * for a User.
 */
export function useTaskOverview() {
  return useQuery({ queryKey: taskKeys.overview(), queryFn: fetchTaskOverview })
}

export function useTask(id: string) {
  return useQuery({
    queryKey: taskKeys.detail(id),
    queryFn: () => fetchTask(id),
  })
}

export function useCategories() {
  return useQuery({
    queryKey: categoryKeys.all,
    queryFn: fetchCategories,
    // A fixed, seeded list.
    staleTime: Infinity,
  })
}

/**
 * Admin only (`GET /api/users` answers 403 to everyone else): every account that can be assigned tasks, read
 * page by page up to {@link ASSIGNABLE_MAX_PAGES} pages.
 */
export function useAssignableUsers(enabled: boolean) {
  return useQuery({
    queryKey: userKeys.assignable(),
    queryFn: fetchAssignableUsers,
    enabled,
  })
}

/** Admin only: one page of accounts, optionally of one role. */
export function useUsers(query: UserQuery) {
  return useQuery({
    queryKey: userKeys.list(query),
    queryFn: () => fetchUsers(query),
    placeholderData: keepPreviousData,
  })
}

// ---- Mutations ------------------------------------------------------------------------------------------

/** After a task changes, cache its new state and refetch every list it may appear in. */
function useTaskSaved() {
  const queryClient = useQueryClient()
  return (task: Task) => {
    queryClient.setQueryData(taskKeys.detail(task.id), task)
    return queryClient.invalidateQueries({ queryKey: taskKeys.lists() })
  }
}

export function useCreateTask() {
  const onSaved = useTaskSaved()
  return useMutation({ mutationFn: createTask, onSuccess: onSaved })
}

export function useUpdateTask() {
  const onSaved = useTaskSaved()
  return useMutation({ mutationFn: updateTask, onSuccess: onSaved })
}

export function useUpdateTaskStatus() {
  const onSaved = useTaskSaved()
  return useMutation({ mutationFn: updateTaskStatus, onSuccess: onSaved })
}

export function useDeleteTask() {
  const queryClient = useQueryClient()
  const forget = (id: string) => {
    // Mark the detail stale without refetching it: the page showing it is about to navigate away, and a
    // refetch now would only flash "not found". Opening it again later refetches and reports the 404.
    void queryClient.invalidateQueries({ queryKey: taskKeys.detail(id), refetchType: 'none' })
    void queryClient.invalidateQueries({ queryKey: taskKeys.lists() })
  }
  return useMutation({
    mutationFn: deleteTask,
    onSuccess: (_, id) => forget(id),
    // 404: someone else already deleted it, so it is gone either way.
    onError: (error, id) =>
      error instanceof ApiError && error.status === 404 ? forget(id) : undefined,
  })
}
