import { AlertTriangle, CircleCheck, CircleDashed, ClipboardList, Timer } from 'lucide-react'
import type { TaskStatus } from '../../types/task'
import { StatCard } from './StatCard'
import type { TaskSummary } from './taskStats'

interface TaskStatCardsProps {
  summary: TaskSummary
  /** The task list filtered to one status, to make the status cards links. */
  statusLink?: (status: TaskStatus) => string
  totalLabel?: string
}

/** Total, Pending, In progress, Completed and Overdue, as five cards. Place them in a grid. */
export function TaskStatCards({
  summary,
  statusLink,
  totalLabel = 'Total tasks',
}: TaskStatCardsProps) {
  return (
    <>
      <StatCard label={totalLabel} value={summary.total} icon={ClipboardList} tone="neutral" />
      <StatCard
        label="Pending"
        value={summary.byStatus.Pending}
        icon={CircleDashed}
        tone="warning"
        to={statusLink?.('Pending')}
        linkLabel="View pending tasks"
      />
      <StatCard
        label="In progress"
        value={summary.byStatus.InProgress}
        icon={Timer}
        tone="primary"
        to={statusLink?.('InProgress')}
        linkLabel="View in-progress tasks"
      />
      <StatCard
        label="Completed"
        value={summary.byStatus.Completed}
        icon={CircleCheck}
        tone="success"
        to={statusLink?.('Completed')}
        linkLabel="View completed tasks"
      />
      <StatCard
        label="Overdue"
        value={summary.overdue}
        icon={AlertTriangle}
        tone={summary.overdue > 0 ? 'danger' : 'neutral'}
        description="Past the due date, not completed"
      />
    </>
  )
}
