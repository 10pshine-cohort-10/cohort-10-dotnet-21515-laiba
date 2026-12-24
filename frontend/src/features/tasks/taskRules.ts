import type { Task } from '../../types/task'
import type { User } from '../../types/user'
import { todayLocalIsoDate } from '../../utils/date'

/** A task is overdue when its due date has passed (in the user's time zone) and it is not completed. */
export function isOverdue(
  task: Pick<Task, 'dueDate' | 'status'>,
  today: string = todayLocalIsoDate(),
): boolean {
  return task.dueDate !== null && task.status !== 'Completed' && task.dueDate < today
}

/** Mirrors the backend: an Admin, or the task's assignee, may change its status. */
export function canChangeStatus(task: Pick<Task, 'assignedToUserId'>, user: User | null): boolean {
  if (!user) {
    return false
  }
  return user.role === 'Admin' || task.assignedToUserId === user.id
}
