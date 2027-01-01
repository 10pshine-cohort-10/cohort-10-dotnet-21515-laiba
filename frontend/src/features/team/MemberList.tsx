import { Link } from 'react-router-dom'
import { Avatar } from '../../components/ui/Avatar'
import { Badge } from '../../components/ui/Badge'
import { buttonClasses } from '../../components/ui/styles'
import { paths } from '../../routes/paths'
import type { UserSummary } from '../../types/user'
import { cn } from '../../utils/cn'
import type { Workload } from '../dashboard/taskStats'

const headerCell = 'px-5 py-2 text-left text-xs font-medium tracking-wide text-text-muted uppercase'
const numberCell = 'px-5 py-3 text-right text-sm tabular-nums'

interface MemberListProps {
  members: UserSummary[]
  /** Each member's assigned tasks; `null` while they are unavailable. */
  workloadFor: ((userId: string) => Workload) | null
  wide: boolean
}

function AssignLink({ member }: { member: UserSummary }) {
  return (
    <Link
      to={`${paths.admin.newTask}?assignee=${encodeURIComponent(member.id)}`}
      aria-label={`Assign a task to ${member.name}`}
      className={buttonClasses('secondary', 'sm')}
    >
      Assign task
    </Link>
  )
}

function RoleBadge({ member }: { member: UserSummary }) {
  return <Badge tone={member.role === 'Admin' ? 'primary' : 'neutral'}>{member.role}</Badge>
}

/**
 * Accounts with their role and assigned tasks. Only User accounts can be assigned tasks (the backend's
 * rule), so Admins show no figures and no "Assign task".
 */
export function MemberList({ members, workloadFor, wide }: MemberListProps) {
  if (!wide) {
    return (
      <ul className="divide-y divide-border">
        {members.map((member) => {
          const workload = member.role === 'User' && workloadFor ? workloadFor(member.id) : null
          return (
            <li key={member.id} className="flex flex-col gap-3 p-4">
              <div className="flex items-start justify-between gap-3">
                <div className="flex min-w-0 items-center gap-3">
                  <Avatar name={member.name} src={member.avatarUrl} />
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium text-text">{member.name}</p>
                    <p className="truncate text-xs text-text-muted">{member.email}</p>
                  </div>
                </div>
                <RoleBadge member={member} />
              </div>
              {workload && (
                <p className="text-xs text-text-muted">
                  <span className="font-medium text-text">{workload.open}</span> open ·{' '}
                  <span className={cn(workload.overdue > 0 && 'font-medium text-danger')}>
                    {workload.overdue} overdue
                  </span>{' '}
                  · {workload.completed} completed
                </p>
              )}
              {member.role === 'User' && (
                <div>
                  <AssignLink member={member} />
                </div>
              )}
            </li>
          )
        })}
      </ul>
    )
  }

  return (
    <table className="w-full border-collapse">
      <thead className="bg-surface-2/60">
        <tr>
          <th scope="col" className={headerCell}>
            Member
          </th>
          <th scope="col" className={headerCell}>
            Role
          </th>
          <th scope="col" className={cn(headerCell, 'text-right')}>
            Open
          </th>
          <th scope="col" className={cn(headerCell, 'text-right')}>
            Overdue
          </th>
          <th scope="col" className={cn(headerCell, 'text-right')}>
            Completed
          </th>
          <th scope="col" className={headerCell}>
            <span className="sr-only">Actions</span>
          </th>
        </tr>
      </thead>
      <tbody className="divide-y divide-border">
        {members.map((member) => {
          const assignable = member.role === 'User'
          const workload = assignable && workloadFor ? workloadFor(member.id) : null
          const figure = (value: number | undefined) =>
            assignable ? (value ?? '–') : <span className="text-text-muted">–</span>
          return (
            <tr key={member.id} className="transition-colors duration-150 hover:bg-surface-2/50">
              <td className="px-5 py-3">
                <div className="flex items-center gap-3">
                  <Avatar name={member.name} src={member.avatarUrl} />
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium text-text">{member.name}</p>
                    <p className="truncate text-xs text-text-muted">{member.email}</p>
                  </div>
                </div>
              </td>
              <td className="px-5 py-3">
                <RoleBadge member={member} />
              </td>
              <td className={cn(numberCell, 'font-medium text-text')}>{figure(workload?.open)}</td>
              <td
                className={cn(
                  numberCell,
                  workload && workload.overdue > 0 ? 'font-medium text-danger' : 'text-text',
                )}
              >
                {figure(workload?.overdue)}
              </td>
              <td className={cn(numberCell, 'text-text')}>{figure(workload?.completed)}</td>
              <td className="px-5 py-3 text-right">
                {assignable && <AssignLink member={member} />}
              </td>
            </tr>
          )
        })}
      </tbody>
    </table>
  )
}
