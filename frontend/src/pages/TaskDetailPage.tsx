import { ArrowLeft, Pencil, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { toApiError } from '../api/errors'
import { Button } from '../components/ui/Button'
import { buttonClasses } from '../components/ui/styles'
import { useTask } from '../features/tasks/api'
import { DeleteTaskDialog } from '../features/tasks/DeleteTaskDialog'
import { TaskDetails, TaskDetailsSkeleton } from '../features/tasks/TaskDetails'
import { TaskLoadError } from '../features/tasks/TaskLoadError'
import { useAuth } from '../hooks/useAuth'
import { PageHeader } from '../layouts/PageHeader'
import { paths, returnPath, taskListPath } from '../routes/paths'

export function TaskDetailPage() {
  const { id = '' } = useParams()
  const { isAdmin } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()
  const task = useTask(id)
  const [deleting, setDeleting] = useState(false)

  // Back to the list exactly as it was left (filters, search, page).
  const backTo = returnPath(location.state, taskListPath(isAdmin))
  const backLink = (
    <Link
      to={backTo}
      className="inline-flex items-center gap-1 text-sm text-text-muted hover:text-text"
    >
      <ArrowLeft aria-hidden="true" className="size-4" />
      {isAdmin ? 'Back to all tasks' : 'Back to my tasks'}
    </Link>
  )

  if (task.isPending) {
    return <TaskDetailsSkeleton />
  }

  if (task.isError) {
    return (
      <TaskLoadError
        error={toApiError(task.error)}
        onRetry={() => void task.refetch()}
        retrying={task.isFetching}
        backTo={backTo}
      />
    )
  }

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        eyebrow={backLink}
        title={task.data.title}
        actions={
          isAdmin && (
            <>
              <Link
                to={paths.admin.editTask(task.data.id)}
                state={{ from: backTo }}
                className={buttonClasses('secondary')}
              >
                <Pencil aria-hidden="true" className="size-4" />
                Edit
              </Link>
              <Button
                variant="danger"
                icon={<Trash2 aria-hidden="true" className="size-4" />}
                onClick={() => setDeleting(true)}
              >
                Delete
              </Button>
            </>
          )
        }
      />
      <TaskDetails task={task.data} />
      {isAdmin && (
        <DeleteTaskDialog
          task={deleting ? task.data : null}
          onClose={() => setDeleting(false)}
          onDeleted={() => navigate(backTo, { replace: true })}
        />
      )}
    </div>
  )
}
