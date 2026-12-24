import { useMemo } from 'react'
import { ErrorState } from '../components/ui/ErrorState'
import { Skeleton } from '../components/ui/Skeleton'
import { OverviewLimitNotice } from '../features/dashboard/OverviewLimitNotice'
import { TaskStatCards } from '../features/dashboard/TaskStatCards'
import { summarizeTasks } from '../features/dashboard/taskStats'
import { useTaskOverview } from '../features/tasks/api'
import { TaskFilters } from '../features/tasks/TaskFilters'
import { TaskList } from '../features/tasks/TaskList'
import { useTaskListQuery } from '../features/tasks/useTaskListQuery'
import { useAuth } from '../hooks/useAuth'
import { PageHeader } from '../layouts/PageHeader'
import { paths } from '../routes/paths'

function firstName(name: string): string {
  return name.trim().split(/\s+/)[0] ?? name
}

/** A User's home: a summary of their assigned tasks, then the tasks themselves. */
export function MyTasksPage() {
  const { user } = useAuth()
  const overview = useTaskOverview()
  const { query, setFilter, setSearch, setPage, clearFilters } = useTaskListQuery()
  const summary = useMemo(
    () => (overview.data ? summarizeTasks(overview.data.tasks) : null),
    [overview.data],
  )

  let figures
  if (overview.isPending) {
    figures = (
      <div role="status" aria-label="Loading summary" className="contents">
        {Array.from({ length: 5 }, (_, index) => (
          <Skeleton key={index} className="h-28 rounded-md" />
        ))}
      </div>
    )
  } else if (overview.isError || !summary) {
    figures = (
      <div className="col-span-full">
        <ErrorState
          title="Your summary could not be loaded"
          message={overview.error?.message ?? 'Please try again.'}
          onRetry={() => void overview.refetch()}
          retrying={overview.isFetching}
        />
      </div>
    )
  } else {
    figures = (
      <TaskStatCards
        summary={summary}
        totalLabel="Assigned to me"
        statusLink={(status) => `${paths.member.tasks}?status=${status}`}
      />
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title={user ? `Welcome back, ${firstName(user.name)}` : 'My tasks'}
        description="The tasks assigned to you. Open a task for its details, and keep its status up to date as you work."
      />
      {overview.data && <OverviewLimitNotice overview={overview.data} />}
      <section
        aria-label="Summary"
        className="grid grid-cols-2 gap-4 md:grid-cols-3 xl:grid-cols-5"
      >
        {figures}
      </section>
      <section aria-labelledby="my-tasks-heading" className="flex flex-col gap-4">
        <h2 id="my-tasks-heading" className="font-heading text-lg font-semibold text-text">
          My tasks
        </h2>
        <TaskFilters
          query={query}
          onFilterChange={setFilter}
          onSearchChange={setSearch}
          onClear={clearFilters}
        />
        <TaskList query={query} onPageChange={setPage} onClearFilters={clearFilters} />
      </section>
    </div>
  )
}
