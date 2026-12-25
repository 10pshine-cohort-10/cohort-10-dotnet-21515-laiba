import { ArrowDownCircle, ArrowUpCircle } from 'lucide-react'
import { Avatar } from '../../components/ui/Avatar'
import { Badge } from '../../components/ui/Badge'
import { Button } from '../../components/ui/Button'
import type { UserSummary } from '../../types/user'

const headerCell = 'px-5 py-2 text-left text-xs font-medium tracking-wide text-text-muted uppercase'

interface UserTableProps {
  users: UserSummary[]
  currentUserId: string
  wide: boolean
  onChangeRole: (user: UserSummary) => void
}

function Identity({ user, isYou }: { user: UserSummary; isYou: boolean }) {
  return (
    <div className="flex min-w-0 items-center gap-3">
      <Avatar name={user.name} src={user.avatarUrl} />
      <div className="min-w-0">
        <p className="flex items-center gap-2 truncate text-sm font-medium text-text">
          <span className="truncate">{user.name}</span>
          {isYou && <Badge>You</Badge>}
        </p>
        <p className="truncate text-xs text-text-muted">{user.email}</p>
      </div>
    </div>
  )
}

function RoleAction({ user, onChangeRole }: { user: UserSummary; onChangeRole: () => void }) {
  const promote = user.role === 'User'
  const Icon = promote ? ArrowUpCircle : ArrowDownCircle
  return (
    <Button
      variant="secondary"
      size="sm"
      icon={<Icon aria-hidden="true" className="size-4" />}
      aria-label={promote ? `Make ${user.name} an Admin` : `Make ${user.name} a User`}
      onClick={onChangeRole}
    >
      {promote ? 'Make Admin' : 'Make User'}
    </Button>
  )
}

function RoleBadge({ user }: { user: UserSummary }) {
  return <Badge tone={user.role === 'Admin' ? 'primary' : 'neutral'}>{user.role}</Badge>
}

/** Every account with its role, and the action that changes it. */
export function UserTable({ users, currentUserId, wide, onChangeRole }: UserTableProps) {
  if (!wide) {
    return (
      <ul className="divide-y divide-border">
        {users.map((user) => (
          <li key={user.id} className="flex flex-col gap-3 p-4">
            <div className="flex items-start justify-between gap-3">
              <Identity user={user} isYou={user.id === currentUserId} />
              <RoleBadge user={user} />
            </div>
            <div>
              <RoleAction user={user} onChangeRole={() => onChangeRole(user)} />
            </div>
          </li>
        ))}
      </ul>
    )
  }

  return (
    <table className="w-full border-collapse">
      <thead className="bg-surface-2/60">
        <tr>
          <th scope="col" className={headerCell}>
            User
          </th>
          <th scope="col" className={headerCell}>
            Role
          </th>
          <th scope="col" className={headerCell}>
            <span className="sr-only">Actions</span>
          </th>
        </tr>
      </thead>
      <tbody className="divide-y divide-border">
        {users.map((user) => (
          <tr key={user.id} className="transition-colors duration-150 hover:bg-surface-2/50">
            <td className="max-w-0 px-5 py-3 sm:w-3/5">
              <Identity user={user} isYou={user.id === currentUserId} />
            </td>
            <td className="px-5 py-3">
              <RoleBadge user={user} />
            </td>
            <td className="px-5 py-3 text-right">
              <RoleAction user={user} onChangeRole={() => onChangeRole(user)} />
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
