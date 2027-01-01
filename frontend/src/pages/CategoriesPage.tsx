import { ArrowRight, FolderKanban } from 'lucide-react'
import { useMemo } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '../components/ui/Alert'
import { Card } from '../components/ui/Card'
import { EmptyState } from '../components/ui/EmptyState'
import { ErrorState } from '../components/ui/ErrorState'
import { tasksByCategory } from '../features/dashboard/categoryStats'
import { OverviewLimitNotice } from '../features/dashboard/OverviewLimitNotice'
import { percent } from '../features/dashboard/taskStats'
import { useCategories, useTaskOverview } from '../features/tasks/api'
import { TaskListSkeleton } from '../features/tasks/TaskListSkeleton'
import { PageHeader } from '../layouts/PageHeader'
import { paths } from '../routes/paths'
import { cn } from '../utils/cn'

const headerCell = 'px-5 py-2 text-left text-xs font-medium tracking-wide text-text-muted uppercase'
const numberCell = 'px-5 py-3 text-right text-sm tabular-nums text-text'

export function CategoriesPage() {
  const categories = useCategories()
  const overview = useTaskOverview()

  const rows = useMemo(
    () => (categories.data ? tasksByCategory(categories.data, overview.data?.tasks ?? []) : []),
    [categories.data, overview.data],
  )
  const figures = (value: number) => (overview.data ? value : '–')
  // Past the overview's limit the counts and shares cover only the loaded tasks: say so in the table too.
  const partial =
    overview.data !== undefined && overview.data.totalCount > overview.data.tasks.length

  let content
  if (categories.isPending) {
    content = <TaskListSkeleton />
  } else if (categories.isError) {
    content = (
      <ErrorState
        title="Categories could not be loaded"
        message={categories.error.message}
        onRetry={() => void categories.refetch()}
        retrying={categories.isFetching}
      />
    )
  } else if (rows.length === 0) {
    content = (
      <EmptyState
        icon={<FolderKanban />}
        title="No categories"
        description="Categories are set up with the system."
      />
    )
  } else {
    content = (
      <table className="w-full min-w-[36rem] border-collapse">
        <thead className="bg-surface-2/60">
          <tr>
            <th scope="col" className={headerCell}>
              Category
            </th>
            <th scope="col" className={cn(headerCell, 'text-right')}>
              {partial ? 'Loaded tasks' : 'Tasks'}
            </th>
            <th scope="col" className={cn(headerCell, 'text-right')}>
              Open
            </th>
            <th scope="col" className={cn(headerCell, 'text-right')}>
              Completed
            </th>
            <th scope="col" className={headerCell}>
              {partial ? 'Share of loaded tasks' : 'Share of all tasks'}
            </th>
            <th scope="col" className={headerCell}>
              <span className="sr-only">Actions</span>
            </th>
          </tr>
        </thead>
        <tbody className="divide-y divide-border">
          {rows.map(({ category, total, open, completed }) => {
            const all = overview.data?.tasks.length ?? 0
            return (
              <tr
                key={category.id}
                className="transition-colors duration-150 hover:bg-surface-2/50"
              >
                <td className="px-5 py-3">
                  <span className="flex items-center gap-3 text-sm font-medium text-text">
                    <span
                      aria-hidden="true"
                      className="flex size-8 items-center justify-center rounded-sm bg-surface-2 text-text-muted"
                    >
                      <FolderKanban className="size-4" />
                    </span>
                    {category.name}
                  </span>
                </td>
                <td className={cn(numberCell, 'font-medium')}>{figures(total)}</td>
                <td className={numberCell}>{figures(open)}</td>
                <td className={numberCell}>{figures(completed)}</td>
                <td className="px-5 py-3">
                  {overview.data ? (
                    <div className="flex items-center gap-3">
                      <div
                        aria-hidden="true"
                        className="h-1.5 w-24 overflow-hidden rounded-full bg-surface-2"
                      >
                        <div
                          className="h-full rounded-full bg-primary"
                          style={{ width: all === 0 ? 0 : `${(total / all) * 100}%` }}
                        />
                      </div>
                      <span className="text-xs text-text-muted tabular-nums">
                        {percent(total, all)}
                      </span>
                    </div>
                  ) : (
                    <span className="text-sm text-text-muted">–</span>
                  )}
                </td>
                <td className="px-5 py-3 text-right">
                  <Link
                    to={`${paths.admin.tasks}?categoryId=${encodeURIComponent(category.id)}`}
                    aria-label={`View ${category.name} tasks`}
                    className="inline-flex items-center gap-1 text-sm font-medium text-primary hover:underline"
                  >
                    View tasks
                    <ArrowRight aria-hidden="true" className="size-4" />
                  </Link>
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title="Categories"
        description="How work is grouped, and how many tasks each category holds. Categories are predefined by the system and can't be added or renamed here."
      />
      {overview.isError && (
        <Alert tone="info">Task figures are unavailable right now; the categories still are.</Alert>
      )}
      {overview.data && <OverviewLimitNotice overview={overview.data} />}
      <Card className="overflow-x-auto">{content}</Card>
    </div>
  )
}
