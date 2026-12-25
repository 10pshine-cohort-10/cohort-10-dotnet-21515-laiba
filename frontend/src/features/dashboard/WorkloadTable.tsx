import { Link } from 'react-router-dom'
import { Avatar } from '../../components/ui/Avatar'
import { buttonClasses } from '../../components/ui/styles'
import { paths } from '../../routes/paths'
import { cn } from '../../utils/cn'
import type { MemberWorkload } from './taskStats'
import { percent } from './taskStats'

const headerCell = 'px-5 py-2 text-left text-xs font-medium tracking-wide text-text-muted uppercase'
const numberCell = 'px-5 py-3 text-right text-sm tabular-nums'

interface WorkloadTableProps {
  rows: MemberWorkload[]
  /** Adds an "Assign task" action per member. */
  showAssign?: boolean
}

/** Tasks per team member: open, in progress, overdue and completed, with a completion bar. */
export function WorkloadTable({ rows, showAssign = false }: WorkloadTableProps) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-[44rem] border-collapse">
        <thead className="bg-surface-2/60">
          <tr>
            <th scope="col" className={headerCell}>
              Member
            </th>
            <th scope="col" className={cn(headerCell, 'text-right')}>
              Open
            </th>
            <th scope="col" className={cn(headerCell, 'text-right')}>
              In progress
            </th>
            <th scope="col" className={cn(headerCell, 'text-right')}>
              Overdue
            </th>
            <th scope="col" className={cn(headerCell, 'text-right')}>
              Completed
            </th>
            <th scope="col" className={headerCell}>
              Completion
            </th>
            {showAssign && (
              <th scope="col" className={headerCell}>
                <span className="sr-only">Actions</span>
              </th>
            )}
          </tr>
        </thead>
        <tbody className="divide-y divide-border">
          {rows.map((row) => {
            const share = row.total === 0 ? 0 : (row.completed / row.total) * 100
            return (
              <tr key={row.member.id}>
                <td className="px-5 py-3">
                  <div className="flex items-center gap-3">
                    <Avatar name={row.member.name} size="sm" />
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium text-text">{row.member.name}</p>
                      <p className="truncate text-xs text-text-muted">{row.member.email}</p>
                    </div>
                  </div>
                </td>
                <td className={cn(numberCell, 'font-medium text-text')}>{row.open}</td>
                <td className={cn(numberCell, 'text-text')}>{row.inProgress}</td>
                <td
                  className={cn(
                    numberCell,
                    row.overdue > 0 ? 'font-medium text-danger' : 'text-text-muted',
                  )}
                >
                  {row.overdue}
                </td>
                <td className={cn(numberCell, 'text-text')}>{row.completed}</td>
                <td className="px-5 py-3">
                  <div className="flex items-center gap-3">
                    <div
                      aria-hidden="true"
                      className="h-1.5 w-24 overflow-hidden rounded-full bg-surface-2"
                    >
                      <div
                        className="h-full rounded-full bg-success"
                        style={{ width: `${share}%` }}
                      />
                    </div>
                    <span className="text-xs text-text-muted tabular-nums">
                      {row.total === 0 ? 'No tasks' : percent(row.completed, row.total)}
                    </span>
                  </div>
                </td>
                {showAssign && (
                  <td className="px-5 py-3 text-right">
                    <Link
                      to={`${paths.admin.newTask}?assignee=${encodeURIComponent(row.member.id)}`}
                      aria-label={`Assign a task to ${row.member.name}`}
                      className={buttonClasses('secondary', 'sm')}
                    >
                      Assign task
                    </Link>
                  </td>
                )}
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
