export const TASK_STATUSES = ['Pending', 'InProgress', 'Completed'] as const
export const TASK_PRIORITIES = ['Low', 'Medium', 'High'] as const

export type TaskStatus = (typeof TASK_STATUSES)[number]
export type TaskPriority = (typeof TASK_PRIORITIES)[number]

/** `TaskDto`. `dueDate` is `YYYY-MM-DD`; the timestamps are UTC ISO 8601 ending in `Z`. */
export interface Task {
  id: string
  title: string
  description: string | null
  status: TaskStatus
  priority: TaskPriority
  dueDate: string | null
  categoryId: string
  categoryName: string
  assignedToUserId: string | null
  assignedToName: string | null
  createdByUserId: string
  createdAtUtc: string
  updatedAtUtc: string
}

/** Body of `POST /api/tasks` and `PUT /api/tasks/{id}`. */
export interface SaveTaskRequest {
  title: string
  description: string | null
  priority: TaskPriority
  dueDate: string | null
  categoryId: string
  assignedToUserId: string | null
}

/** Query of `GET /api/tasks`; unset filters are left out. */
export interface TaskQuery {
  page: number
  pageSize: number
  search?: string
  status?: TaskStatus
  priority?: TaskPriority
  categoryId?: string
}
