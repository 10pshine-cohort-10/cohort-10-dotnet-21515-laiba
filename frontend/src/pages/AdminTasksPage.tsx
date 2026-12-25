import { Plus } from 'lucide-react'
import { Link } from 'react-router-dom'
import { buttonClasses } from '../components/ui/styles'
import { TaskFilters } from '../features/tasks/TaskFilters'
import { TaskList } from '../features/tasks/TaskList'
import { useTaskListQuery } from '../features/tasks/useTaskListQuery'
import { PageHeader } from '../layouts/PageHeader'
import { paths } from '../routes/paths'

export function AdminTasksPage() {
  const { query, setFilter, setSearch, setPage, clearFilters } = useTaskListQuery()

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title="All tasks"
        description="Every task in the workspace. Search, filter, and open a task to edit, reassign or delete it."
        actions={
          <Link to={paths.admin.newTask} className={buttonClasses('primary')}>
            <Plus aria-hidden="true" className="size-4" />
            Create task
          </Link>
        }
      />
      <TaskFilters
        query={query}
        onFilterChange={setFilter}
        onSearchChange={setSearch}
        onClear={clearFilters}
      />
      <TaskList query={query} onPageChange={setPage} onClearFilters={clearFilters} />
    </div>
  )
}
