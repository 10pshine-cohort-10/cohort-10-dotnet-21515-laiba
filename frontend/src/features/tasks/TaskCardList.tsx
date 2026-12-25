import { Tag, UserRound } from 'lucide-react'
import { cn } from '../../utils/cn'
import { DueDate, PriorityBadge, StatusBadge } from './TaskBadges'
import { TaskRowActions } from './TaskRowActions'
import { TaskStatusSelect } from './TaskStatusSelect'
import type { TaskListItemsProps } from './TaskTable'
import { TaskTitleLink } from './TaskTitleLink'
import { canChangeStatus, isOverdue } from './taskRules'

/** The task list on small screens: one stacked card per task. */
export function TaskCardList({ tasks, user, onDelete, returnTo }: TaskListItemsProps) {
  const isAdmin = user?.role === 'Admin'

  return (
    <ul className="divide-y divide-border">
      {tasks.map((task) => (
        <li
          key={task.id}
          className={cn('flex flex-col gap-4 p-4', isOverdue(task) && 'bg-danger/5')}
        >
          <div className="flex items-start justify-between gap-2">
            <div className="flex min-w-0 flex-col gap-1">
              <TaskTitleLink task={task} returnTo={returnTo} />
              <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-text-muted">
                <span className="inline-flex items-center gap-1">
                  <Tag aria-hidden="true" className="size-3" />
                  {task.categoryName}
                </span>
                {isAdmin && (
                  <span className="inline-flex items-center gap-1">
                    <UserRound aria-hidden="true" className="size-3" />
                    {task.assignedToName ?? 'Unassigned'}
                  </span>
                )}
              </div>
            </div>
            {isAdmin && (
              <TaskRowActions task={task} onDelete={() => onDelete(task)} returnTo={returnTo} />
            )}
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {canChangeStatus(task, user) ? (
              <TaskStatusSelect task={task} />
            ) : (
              <StatusBadge status={task.status} />
            )}
            <PriorityBadge priority={task.priority} />
          </div>
          <DueDate task={task} />
        </li>
      ))}
    </ul>
  )
}
