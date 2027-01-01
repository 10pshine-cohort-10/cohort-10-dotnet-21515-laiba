import { Avatar } from '../../components/ui/Avatar'
import type { Task } from '../../types/task'
import { formatDateTime } from '../../utils/date'
import { PriorityBadge } from '../tasks/TaskBadges'
import { TaskTitleLink } from '../tasks/TaskTitleLink'

interface LatestAssignmentsProps {
  tasks: Task[]
  returnTo: string
}

/** The newest tasks that have an assignee, as "who has what". */
export function LatestAssignments({ tasks, returnTo }: LatestAssignmentsProps) {
  return (
    <ul className="divide-y divide-border">
      {tasks.map((task) => (
        <li key={task.id} className="flex items-start gap-3 px-5 py-3">
          <Avatar name={task.assignedToName ?? '?'} size="sm" />
          <div className="flex min-w-0 flex-1 flex-col gap-1">
            <p className="text-sm text-text">
              <span className="font-medium">{task.assignedToName}</span>
              <span className="text-text-muted"> was assigned</span>
            </p>
            <span className="truncate text-sm">
              <TaskTitleLink task={task} returnTo={returnTo} />
            </span>
            <div className="flex flex-wrap items-center gap-2">
              <PriorityBadge priority={task.priority} />
              <time dateTime={task.createdAtUtc} className="text-xs text-text-muted">
                {formatDateTime(task.createdAtUtc)}
              </time>
            </div>
          </div>
        </li>
      ))}
    </ul>
  )
}
