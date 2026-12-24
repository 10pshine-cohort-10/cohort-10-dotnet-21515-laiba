import { Users } from 'lucide-react'
import { useMemo } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Alert } from '../components/ui/Alert'
import { Card } from '../components/ui/Card'
import { EmptyState } from '../components/ui/EmptyState'
import { ErrorState } from '../components/ui/ErrorState'
import { Pagination } from '../components/ui/Pagination'
import { Select } from '../components/ui/Select'
import { workloadByAssignee, workloadFor } from '../features/dashboard/taskStats'
import { useTaskOverview, useUsers } from '../features/tasks/api'
import { TaskListSkeleton } from '../features/tasks/TaskListSkeleton'
import { MemberList } from '../features/team/MemberList'
import { parseUserQuery, roleFilter, toUserSearchParams } from '../features/users/userSearchParams'
import { useMediaQuery } from '../hooks/useMediaQuery'
import { PageHeader } from '../layouts/PageHeader'
import { paths } from '../routes/paths'
import { ROLES } from '../types/user'

const ROLE_OPTIONS = ROLES.map((role) => ({ value: role, label: role }))

export function TeamPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const query = useMemo(() => parseUserQuery(searchParams), [searchParams])
  const users = useUsers(query)
  const overview = useTaskOverview()
  const isWide = useMediaQuery('(min-width: 768px)')

  const workloads = useMemo(
    () => (overview.data ? workloadByAssignee(overview.data.tasks) : null),
    [overview.data],
  )

  let content
  if (users.isPending) {
    content = <TaskListSkeleton />
  } else if (users.isError) {
    content = (
      <ErrorState
        title="Team members could not be loaded"
        message={users.error.message}
        onRetry={() => void users.refetch()}
        retrying={users.isFetching}
      />
    )
  } else if (users.data.items.length === 0) {
    content = (
      <EmptyState
        icon={<Users />}
        title={query.role ? `No accounts with the ${query.role} role` : 'No accounts yet'}
        description="People who register get the User role and appear here."
      />
    )
  } else {
    content = (
      <div
        aria-busy={users.isPlaceholderData || undefined}
        className={users.isPlaceholderData ? 'opacity-60' : undefined}
      >
        <MemberList
          members={users.data.items}
          workloadFor={workloads ? (id) => workloadFor(workloads, id) : null}
          wide={isWide}
        />
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title="Team members"
        description="Everyone with an account, with the tasks assigned to them. Only accounts with the User role can be assigned tasks."
      />

      {overview.isError && (
        <Alert tone="info">
          Task figures are unavailable right now; the member list still works.
        </Alert>
      )}

      <Card className="flex flex-col gap-4 p-4 sm:flex-row sm:items-end sm:justify-between">
        <Select
          id="team-role"
          label="Role"
          placeholder="All roles"
          options={ROLE_OPTIONS}
          value={query.role ?? ''}
          onChange={(event) =>
            setSearchParams(
              toUserSearchParams({
                ...query,
                page: 1,
                role: roleFilter(event.target.value),
              }),
            )
          }
          className="sm:w-48"
        />
        <p className="text-xs text-text-muted">
          Accounts are created by registering. Change roles in{' '}
          <Link to={paths.admin.users} className="font-medium text-primary hover:underline">
            User management
          </Link>
          .
        </p>
      </Card>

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
            itemLabel={users.data.totalCount === 1 ? 'member' : 'members'}
          />
        )}
      </div>
    </div>
  )
}
