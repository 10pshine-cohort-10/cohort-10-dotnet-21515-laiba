import { UserCog } from 'lucide-react'
import { useCallback, useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { toApiError } from '../api/errors'
import { Card } from '../components/ui/Card'
import { EmptyState } from '../components/ui/EmptyState'
import { ErrorState } from '../components/ui/ErrorState'
import { Pagination } from '../components/ui/Pagination'
import { useToast } from '../components/ui/toastContext'
import { useUsers } from '../features/tasks/api'
import { TaskListSkeleton } from '../features/tasks/TaskListSkeleton'
import { useChangeRole } from '../features/users/api'
import { RoleChangeDialog } from '../features/users/RoleChangeDialog'
import { UserFilters } from '../features/users/UserFilters'
import { parseUserQuery, toUserSearchParams } from '../features/users/userSearchParams'
import { UserTable } from '../features/users/UserTable'
import { useAuth } from '../hooks/useAuth'
import { useMediaQuery } from '../hooks/useMediaQuery'
import { PageHeader } from '../layouts/PageHeader'
import type { Role, UserSummary } from '../types/user'

export function UserManagementPage() {
  const { user: currentUser, logout } = useAuth()
  const { showToast } = useToast()
  const [searchParams, setSearchParams] = useSearchParams()
  const query = useMemo(() => parseUserQuery(searchParams), [searchParams])
  const users = useUsers(query)
  const changeRole = useChangeRole()
  const isWide = useMediaQuery('(min-width: 768px)')
  const [target, setTarget] = useState<UserSummary | null>(null)

  const currentUserId = currentUser?.id ?? ''
  const isSelf = target?.id === currentUserId

  const onSearchChange = useCallback(
    (search: string) =>
      setSearchParams(toUserSearchParams({ ...query, page: 1, search: search || undefined })),
    [query, setSearchParams],
  )

  const closeDialog = () => {
    setTarget(null)
    changeRole.reset()
  }

  const confirmChange = () => {
    if (!target) {
      return
    }
    const role: Role = target.role === 'User' ? 'Admin' : 'User'
    changeRole.mutate(
      { userId: target.id, role },
      {
        onSuccess: (updated) => {
          setTarget(null)
          if (isSelf) {
            // The change ended this session; sign out now rather than on the next request.
            logout()
            return
          }
          showToast(
            `${updated.name} is now ${updated.role === 'Admin' ? 'an Admin' : 'a User'}.`,
            'success',
          )
        },
      },
    )
  }

  // A page past the end (an old link, or accounts removed since): move to the last page, as the task list does.
  const data = users.data
  const pageOutOfRange = data !== undefined && data.totalPages > 0 && query.page > data.totalPages
  useEffect(() => {
    if (pageOutOfRange && !users.isPlaceholderData) {
      setSearchParams(toUserSearchParams({ ...query, page: data.totalPages }), { replace: true })
    }
  }, [pageOutOfRange, users.isPlaceholderData, data, query, setSearchParams])

  const filtered = Boolean(query.search || query.role)
  let content
  if (users.isPending) {
    content = <TaskListSkeleton />
  } else if (users.isError) {
    content = (
      <ErrorState
        title="Users could not be loaded"
        message={users.error.message}
        onRetry={() => void users.refetch()}
        retrying={users.isFetching}
      />
    )
  } else if (users.data.items.length === 0 && users.data.totalCount > 0) {
    content = (
      <EmptyState
        icon={<UserCog />}
        title="No users on this page"
        description={`There are ${users.data.totalCount} matching accounts; going to the last page with any.`}
      />
    )
  } else if (users.data.items.length === 0) {
    content = (
      <EmptyState
        icon={<UserCog />}
        title={filtered ? 'No users match these filters' : 'No accounts yet'}
        description={
          filtered ? 'Try another name, email or role.' : 'People who register appear here.'
        }
      />
    )
  } else {
    content = (
      <div
        aria-busy={users.isPlaceholderData || undefined}
        className={users.isPlaceholderData ? 'opacity-60' : undefined}
      >
        <UserTable
          users={users.data.items}
          currentUserId={currentUserId}
          wide={isWide}
          onChangeRole={setTarget}
        />
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title="User management"
        description="Every account and its role. Admins manage all tasks and roles; Users work on the tasks assigned to them. There is always at least one Admin."
      />

      <UserFilters
        search={query.search ?? ''}
        role={query.role}
        onSearchChange={onSearchChange}
        onRoleChange={(role) => setSearchParams(toUserSearchParams({ ...query, page: 1, role }))}
      />

      <div className="flex flex-col gap-4">
        <Card className="overflow-x-auto">{content}</Card>
        {users.data && users.data.totalCount > 0 && (
          <Pagination
            page={users.data.page}
            totalPages={users.data.totalPages}
            totalCount={users.data.totalCount}
            pageSize={users.data.pageSize}
            onPageChange={(page) => setSearchParams(toUserSearchParams({ ...query, page }))}
            disabled={users.isPlaceholderData}
            itemLabel={users.data.totalCount === 1 ? 'user' : 'users'}
          />
        )}
      </div>

      <RoleChangeDialog
        user={target}
        isSelf={isSelf}
        pending={changeRole.isPending}
        error={changeRole.isError ? toApiError(changeRole.error).message : null}
        onConfirm={confirmChange}
        onCancel={closeDialog}
      />
    </div>
  )
}
