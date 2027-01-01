import type { Task } from '../../types/task'
import { DueDate, StatusBadge } from '../tasks/TaskBadges'
import { TaskTitleLink } from '../tasks/TaskTitleLink'

const headerCell = 'px-5 py-2 text-left text-xs font-medium tracking-wide text-text-muted uppercase'

interface RecentTasksTableProps {
  tasks: Task[]
  returnTo: string
}

/** A compact, read-only table of a few tasks. */
export function RecentTasksTable({ tasks, returnTo }: RecentTasksTableProps) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-[36rem] border-collapse">
        <thead className="bg-surface-2/60">
          <tr>
            <th scope="col" className={headerCell}>
              Task
            </th>
            <th scope="col" className={headerCell}>
              Assignee
            </th>
            <th scope="col" className={headerCell}>
              Status
            </th>
            <th scope="col" className={headerCell}>
              Due date
            </th>
          </tr>
        </thead>
        <tbody className="divide-y divide-border">
          {tasks.map((task) => (
            <tr key={task.id}>
              <td className="max-w-64 px-5 py-3">
                <div className="flex flex-col gap-0.5">
                  <span className="truncate text-sm">
                    <TaskTitleLink task={task} returnTo={returnTo} />
                  </span>
                  <span className="text-xs text-text-muted">{task.categoryName}</span>
                </div>
              </td>
              <td className="px-5 py-3 text-sm text-text">
                {task.assignedToName ?? <span className="text-text-muted">Unassigned</span>}
              </td>
              <td className="px-5 py-3">
                <StatusBadge status={task.status} />
              </td>
              <td className="px-5 py-3 whitespace-nowrap">
                <DueDate task={task} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
