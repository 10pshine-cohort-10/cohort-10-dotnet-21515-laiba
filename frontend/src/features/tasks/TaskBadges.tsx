import { AlertTriangle, ArrowDown, ArrowRight, ArrowUp, CalendarDays } from 'lucide-react'
import { Badge } from '../../components/ui/Badge'
import type { Task, TaskPriority, TaskStatus } from '../../types/task'
import { cn } from '../../utils/cn'
import { formatDate } from '../../utils/date'
import { PRIORITY_LABELS, PRIORITY_TONES, STATUS_LABELS, STATUS_TONES } from './taskLabels'
import { isOverdue } from './taskRules'

export function StatusBadge({ status }: { status: TaskStatus }) {
  return (
    <Badge tone={STATUS_TONES[status]} dot>
      {STATUS_LABELS[status]}
    </Badge>
  )
}

const priorityIcons = { Low: ArrowDown, Medium: ArrowRight, High: ArrowUp } as const

export function PriorityBadge({ priority }: { priority: TaskPriority }) {
  const Icon = priorityIcons[priority]
  return (
    <Badge tone={PRIORITY_TONES[priority]}>
      <Icon aria-hidden="true" className="size-3" />
      {PRIORITY_LABELS[priority]}
    </Badge>
  )
}

/** The due date, marked (in text as well as colour) when the task is overdue. */
export function DueDate({ task }: { task: Pick<Task, 'dueDate' | 'status'> }) {
  if (!task.dueDate) {
    return <span className="text-sm text-text-muted">No due date</span>
  }

  const overdue = isOverdue(task)
  const Icon = overdue ? AlertTriangle : CalendarDays
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 text-sm',
        overdue ? 'font-medium text-danger' : 'text-text',
      )}
    >
      <Icon aria-hidden="true" className="size-4 shrink-0" />
      <time dateTime={task.dueDate}>{formatDate(task.dueDate)}</time>
      {overdue && <span className="text-xs">(overdue)</span>}
    </span>
  )
}
