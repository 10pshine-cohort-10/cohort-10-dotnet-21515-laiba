import type { TaskPriority, TaskStatus } from '../../types/task'

// SVG fills read the design tokens directly, so the charts follow the theme like everything else.
// Same mapping as the status badges: Pending -> warning, In progress -> primary, Completed -> success.
export const STATUS_COLORS: Record<TaskStatus, string> = {
  Pending: 'var(--color-warning)',
  InProgress: 'var(--color-primary)',
  Completed: 'var(--color-success)',
}

export const PRIORITY_BAR_CLASSES: Record<TaskPriority, string> = {
  High: 'bg-danger',
  Medium: 'bg-warning',
  Low: 'bg-text-muted/50',
}
