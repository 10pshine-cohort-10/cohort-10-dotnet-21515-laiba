import type { BadgeTone } from '../../components/ui/Badge'
import type { SelectOption } from '../../components/ui/Select'
import {
  TASK_PRIORITIES,
  TASK_STATUSES,
  type TaskPriority,
  type TaskStatus,
} from '../../types/task'

export const STATUS_LABELS: Record<TaskStatus, string> = {
  Pending: 'Pending',
  InProgress: 'In progress',
  Completed: 'Completed',
}

export const PRIORITY_LABELS: Record<TaskPriority, string> = {
  Low: 'Low',
  Medium: 'Medium',
  High: 'High',
}

// Status colours follow the design system: Pending -> warning, InProgress -> primary, Completed -> success.
export const STATUS_TONES: Record<TaskStatus, BadgeTone> = {
  Pending: 'warning',
  InProgress: 'primary',
  Completed: 'success',
}

export const PRIORITY_TONES: Record<TaskPriority, BadgeTone> = {
  Low: 'neutral',
  Medium: 'warning',
  High: 'danger',
}

export const STATUS_OPTIONS: SelectOption[] = TASK_STATUSES.map((status) => ({
  value: status,
  label: STATUS_LABELS[status],
}))

export const PRIORITY_OPTIONS: SelectOption[] = TASK_PRIORITIES.map((priority) => ({
  value: priority,
  label: PRIORITY_LABELS[priority],
}))
