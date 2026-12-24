import {
  TASK_PRIORITIES,
  TASK_STATUSES,
  type Task,
  type TaskPriority,
  type TaskStatus,
} from '../../types/task'
import type { UserSummary } from '../../types/user'
import { todayLocalIsoDate } from '../../utils/date'
import { isOverdue } from '../tasks/taskRules'

export interface TaskSummary {
  total: number
  byStatus: Record<TaskStatus, number>
  byPriority: Record<TaskPriority, number>
  overdue: number
  unassigned: number
}

function zeroes<K extends string>(keys: readonly K[]): Record<K, number> {
  return Object.fromEntries(keys.map((key) => [key, 0])) as Record<K, number>
}

/** Counts by status and priority, plus overdue and unassigned tasks. */
export function summarizeTasks(tasks: Task[], today: string = todayLocalIsoDate()): TaskSummary {
  const summary: TaskSummary = {
    total: tasks.length,
    byStatus: zeroes(TASK_STATUSES),
    byPriority: zeroes(TASK_PRIORITIES),
    overdue: 0,
    unassigned: 0,
  }
  for (const task of tasks) {
    summary.byStatus[task.status] += 1
    summary.byPriority[task.priority] += 1
    if (isOverdue(task, today)) summary.overdue += 1
    if (!task.assignedToUserId) summary.unassigned += 1
  }
  return summary
}

/** `part` as a whole-number percentage of `total`, e.g. "25%". */
export function percent(part: number, total: number): string {
  return total === 0 ? '0%' : `${Math.round((part / total) * 100)}%`
}

const newestFirst = (a: Task, b: Task) => b.createdAtUtc.localeCompare(a.createdAtUtc)

/** The most recently created tasks. */
export function recentTasks(tasks: Task[], limit = 5): Task[] {
  return [...tasks].sort(newestFirst).slice(0, limit)
}

/** The most recently created tasks that have an assignee. */
export function latestAssignments(tasks: Task[], limit = 5): Task[] {
  return tasks
    .filter((task) => task.assignedToUserId)
    .sort(newestFirst)
    .slice(0, limit)
}

export interface Workload {
  open: number
  inProgress: number
  completed: number
  overdue: number
  total: number
}

const emptyWorkload = (): Workload => ({
  open: 0,
  inProgress: 0,
  completed: 0,
  overdue: 0,
  total: 0,
})

/** Each assignee's tasks, keyed by user id. "Open" is Pending plus In progress. */
export function workloadByAssignee(
  tasks: Task[],
  today: string = todayLocalIsoDate(),
): Map<string, Workload> {
  const workloads = new Map<string, Workload>()
  for (const task of tasks) {
    if (!task.assignedToUserId) continue
    const workload = workloads.get(task.assignedToUserId) ?? emptyWorkload()
    workload.total += 1
    if (task.status === 'Completed') {
      workload.completed += 1
    } else {
      workload.open += 1
      if (task.status === 'InProgress') workload.inProgress += 1
    }
    if (isOverdue(task, today)) workload.overdue += 1
    workloads.set(task.assignedToUserId, workload)
  }
  return workloads
}

export interface MemberWorkload extends Workload {
  member: UserSummary
}

/** Every member with their workload (members without tasks included), busiest first. */
export function teamWorkload(
  members: UserSummary[],
  workloads: Map<string, Workload>,
): MemberWorkload[] {
  return members
    .map((member) => ({ member, ...(workloads.get(member.id) ?? emptyWorkload()) }))
    .sort((a, b) => b.open - a.open || a.member.name.localeCompare(b.member.name))
}

export function workloadFor(workloads: Map<string, Workload>, userId: string): Workload {
  return workloads.get(userId) ?? emptyWorkload()
}
