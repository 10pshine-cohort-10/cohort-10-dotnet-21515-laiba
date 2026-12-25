import { Alert } from '../../components/ui/Alert'
import { ConfirmDialog } from '../../components/ui/ConfirmDialog'
import type { UserSummary } from '../../types/user'

interface RoleChangeDialogProps {
  /** The user whose role would change; `null` closes the dialog. */
  user: UserSummary | null
  isSelf: boolean
  pending: boolean
  error: string | null
  onConfirm: () => void
  onCancel: () => void
}

/** Asks before a role change, saying exactly what the new role allows and what happens to the session. */
export function RoleChangeDialog({
  user,
  isSelf,
  pending,
  error,
  onConfirm,
  onCancel,
}: RoleChangeDialogProps) {
  const promote = user?.role === 'User'
  const name = user?.name ?? ''

  return (
    <ConfirmDialog
      open={user !== null}
      title={promote ? `Make ${name} an Admin?` : `Make ${name} a User?`}
      confirmLabel={promote ? 'Make Admin' : 'Make User'}
      onConfirm={onConfirm}
      onCancel={onCancel}
      pending={pending}
    >
      <div className="flex flex-col gap-3 text-sm text-text-muted">
        {promote ? (
          <p>
            Admins can create, assign, edit and delete every task, and manage every account's role.
            Admins can't be assigned tasks.
          </p>
        ) : (
          <p>
            Users only see and update the tasks assigned to them. They lose access to the Admin
            console.
          </p>
        )}
        {isSelf ? (
          <Alert>
            You are changing your own role. You will be signed out and lose access to the Admin
            console.
          </Alert>
        ) : (
          <p>{name} will be signed out and the new role applies when they sign in again.</p>
        )}
        {error && <Alert>{error}</Alert>}
      </div>
    </ConfirmDialog>
  )
}
