import type { ReactNode } from 'react'
import { Card } from '../../components/ui/Card'
import { Skeleton } from '../../components/ui/Skeleton'
import { useAuth } from '../../hooks/useAuth'
import type { Task } from '../../types/task'
import { formatDateTime } from '../../utils/date'
import { DueDate, PriorityBadge, StatusBadge } from './TaskBadges'
import { TaskStatusSelect } from './TaskStatusSelect'
import { canChangeStatus } from './taskRules'

function Detail({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-1">
      <dt className="text-xs font-medium tracking-wide text-text-muted uppercase">{label}</dt>
      <dd className="text-sm text-text">{children}</dd>
    </div>
  )
}

/** Every field of one task, with the status control for those allowed to change it. */
export function TaskDetails({ task }: { task: Task }) {
  const { user } = useAuth()

  return (
    <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
      <Card className="p-6 lg:col-span-2">
        <h2 className="font-heading text-base font-semibold text-text">Description</h2>
        {task.description ? (
          <p className="mt-4 text-sm leading-6 whitespace-pre-wrap text-text break-words">
            {task.description}
          </p>
        ) : (
          <p className="mt-4 text-sm text-text-muted">No description.</p>
        )}
      </Card>

      <Card className="p-6">
        <dl className="flex flex-col gap-6">
          <Detail label="Status">
            {canChangeStatus(task, user) ? (
              <TaskStatusSelect task={task} />
            ) : (
              <StatusBadge status={task.status} />
            )}
          </Detail>
          <Detail label="Priority">
            <PriorityBadge priority={task.priority} />
          </Detail>
          <Detail label="Due date">
            <DueDate task={task} />
          </Detail>
          <Detail label="Category">{task.categoryName}</Detail>
          <Detail label="Assignee">
            {task.assignedToName ?? <span className="text-text-muted">Unassigned</span>}
          </Detail>
          <div className="flex flex-col gap-4 border-t border-border pt-6">
            <Detail label="Created">
              <time dateTime={task.createdAtUtc}>{formatDateTime(task.createdAtUtc)}</time>
            </Detail>
            <Detail label="Last updated">
              <time dateTime={task.updatedAtUtc}>{formatDateTime(task.updatedAtUtc)}</time>
            </Detail>
          </div>
        </dl>
      </Card>
    </div>
  )
}

export function TaskDetailsSkeleton() {
  return (
    <div role="status" aria-label="Loading task" className="flex flex-col gap-6">
      <Skeleton className="h-8 w-1/2" />
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        <Skeleton className="h-48 lg:col-span-2" />
        <Skeleton className="h-80" />
      </div>
    </div>
  )
}
