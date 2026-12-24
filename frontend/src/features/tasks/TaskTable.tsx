import type { Task } from '../../types/task'
import type { User } from '../../types/user'
import { cn } from '../../utils/cn'
import { DueDate, PriorityBadge, StatusBadge } from './TaskBadges'
import { TaskRowActions } from './TaskRowActions'
import { TaskStatusSelect } from './TaskStatusSelect'
import { TaskTitleLink } from './TaskTitleLink'
import { canChangeStatus, isOverdue } from './taskRules'

export interface TaskListItemsProps {
  tasks: Task[]
  user: User | null
  onDelete: (task: Task) => void
  returnTo: string
}

const headerCell = 'px-4 py-2 text-left text-xs font-medium tracking-wide text-text-muted uppercase'

/** The task list on wider screens. */
export function TaskTable({ tasks, user, onDelete, returnTo }: TaskListItemsProps) {
  const isAdmin = user?.role === 'Admin'

  return (
    <table className="w-full border-collapse">
      <thead className="border-b border-border bg-surface-2/60">
        <tr>
          <th scope="col" className={headerCell}>
            Task
          </th>
          <th scope="col" className={headerCell}>
            Status
          </th>
          <th scope="col" className={headerCell}>
            Priority
          </th>
          <th scope="col" className={headerCell}>
            Due date
          </th>
          {isAdmin && (
            <th scope="col" className={headerCell}>
              Assignee
            </th>
          )}
          {isAdmin && (
            <th scope="col" className={headerCell}>
              <span className="sr-only">Actions</span>
            </th>
          )}
        </tr>
      </thead>
      <tbody className="divide-y divide-border">
        {tasks.map((task) => (
          <tr
            key={task.id}
            className={cn(
              'transition-colors duration-150 hover:bg-surface-2/50',
              isOverdue(task) && 'bg-danger/5',
            )}
          >
            <td className="max-w-xs px-4 py-4">
              <div className="flex flex-col gap-1">
                <TaskTitleLink task={task} returnTo={returnTo} />
                <span className="text-xs text-text-muted">{task.categoryName}</span>
              </div>
            </td>
            <td className="px-4 py-4">
              {canChangeStatus(task, user) ? (
                <TaskStatusSelect task={task} />
              ) : (
                <StatusBadge status={task.status} />
              )}
            </td>
            <td className="px-4 py-4">
              <PriorityBadge priority={task.priority} />
            </td>
            <td className="px-4 py-4 whitespace-nowrap">
              <DueDate task={task} />
            </td>
            {isAdmin && (
              <td className="px-4 py-4 text-sm">
                {task.assignedToName ?? <span className="text-text-muted">Unassigned</span>}
              </td>
            )}
            {isAdmin && (
              <td className="px-4 py-4">
                <TaskRowActions task={task} onDelete={() => onDelete(task)} returnTo={returnTo} />
              </td>
            )}
          </tr>
        ))}
      </tbody>
    </table>
  )
}
