import { ClipboardList, SearchX } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { Button } from '../../components/ui/Button'
import { Card } from '../../components/ui/Card'
import { EmptyState } from '../../components/ui/EmptyState'
import { ErrorState } from '../../components/ui/ErrorState'
import { Pagination } from '../../components/ui/Pagination'
import { buttonClasses } from '../../components/ui/styles'
import { useAuth } from '../../hooks/useAuth'
import { useMediaQuery } from '../../hooks/useMediaQuery'
import { paths } from '../../routes/paths'
import type { Task, TaskQuery } from '../../types/task'
import { useTasks } from './api'
import { DeleteTaskDialog } from './DeleteTaskDialog'
import { TaskCardList } from './TaskCardList'
import { TaskListSkeleton } from './TaskListSkeleton'
import { hasActiveFilters } from './taskSearchParams'
import { TaskTable } from './TaskTable'

interface TaskListProps {
  query: TaskQuery
  onPageChange: (page: number, options?: { replace?: boolean }) => void
  onClearFilters: () => void
}

/** Loads one page of tasks and shows it, with loading, error and empty states and pagination. */
export function TaskList({ query, onPageChange, onClearFilters }: TaskListProps) {
  const { user, isAdmin } = useAuth()
  const location = useLocation()
  const isWide = useMediaQuery('(min-width: 768px)')
  const tasks = useTasks(query)
  const [taskToDelete, setTaskToDelete] = useState<Task | null>(null)

  const data = tasks.data
  const pageOutOfRange = data !== undefined && data.totalPages > 0 && query.page > data.totalPages

  // A stale link or the last task of the last page deleted: go to the last page that exists.
  useEffect(() => {
    if (pageOutOfRange && !tasks.isPlaceholderData) {
      onPageChange(data.totalPages, { replace: true })
    }
  }, [pageOutOfRange, tasks.isPlaceholderData, data, onPageChange])

  const returnTo = `${location.pathname}${location.search}`

  let content
  if (tasks.isPending) {
    content = <TaskListSkeleton />
  } else if (tasks.isError) {
    content = (
      <ErrorState
        title="Tasks could not be loaded"
        message={tasks.error.message}
        onRetry={() => void tasks.refetch()}
        retrying={tasks.isFetching}
      />
    )
  } else if (tasks.data.items.length === 0) {
    content = hasActiveFilters(query) ? (
      <EmptyState
        icon={<SearchX />}
        title="No tasks match these filters"
        description="Try a different search or remove some filters."
        action={
          <Button variant="secondary" onClick={onClearFilters}>
            Clear filters
          </Button>
        }
      />
    ) : (
      <EmptyState
        icon={<ClipboardList />}
        title={isAdmin ? 'No tasks yet' : 'No tasks assigned to you'}
        description={
          isAdmin
            ? 'Create the first task and assign it to a team member.'
            : 'When an Admin assigns a task to you, it will appear here.'
        }
        action={
          isAdmin && (
            <Link to={paths.admin.newTask} className={buttonClasses('primary')}>
              Create task
            </Link>
          )
        }
      />
    )
  } else {
    const List = isWide ? TaskTable : TaskCardList
    content = (
      <div
        aria-busy={tasks.isPlaceholderData || undefined}
        className={tasks.isPlaceholderData ? 'opacity-60' : undefined}
      >
        <List tasks={tasks.data.items} user={user} onDelete={setTaskToDelete} returnTo={returnTo} />
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-4">
      <Card className="overflow-x-auto">{content}</Card>
      {data && data.totalCount > 0 && (
        <Pagination
          page={data.page}
          totalPages={data.totalPages}
          totalCount={data.totalCount}
          pageSize={data.pageSize}
          onPageChange={(page) => onPageChange(page)}
          disabled={tasks.isPlaceholderData}
          itemLabel={data.totalCount === 1 ? 'task' : 'tasks'}
        />
      )}
      {isAdmin && <DeleteTaskDialog task={taskToDelete} onClose={() => setTaskToDelete(null)} />}
    </div>
  )
}
