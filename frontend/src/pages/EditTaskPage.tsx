import { ArrowLeft } from 'lucide-react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { toApiError } from '../api/errors'
import { useToast } from '../components/ui/toastContext'
import { useTask, useUpdateTask } from '../features/tasks/api'
import { TaskForm, TaskFormSkeleton } from '../features/tasks/TaskForm'
import { TaskLoadError } from '../features/tasks/TaskLoadError'
import { PageHeader } from '../layouts/PageHeader'
import { paths, returnPath } from '../routes/paths'

export function EditTaskPage() {
  const { id = '' } = useParams()
  const location = useLocation()
  const navigate = useNavigate()
  const { showToast } = useToast()
  const task = useTask(id)
  const updateTask = useUpdateTask()

  const listPath = returnPath(location.state, paths.admin.tasks)
  const detailState = { from: listPath }

  let content
  if (task.isPending) {
    content = <TaskFormSkeleton />
  } else if (task.isError) {
    content = (
      <TaskLoadError
        error={toApiError(task.error)}
        onRetry={() => void task.refetch()}
        retrying={task.isFetching}
        backTo={listPath}
      />
    )
  } else {
    content = (
      <TaskForm
        // A fresh form per task, so switching between tasks never keeps the previous values.
        key={task.data.id}
        task={task.data}
        submitLabel="Save changes"
        onCancel={() => navigate(paths.admin.taskDetail(id), { state: detailState })}
        onSubmit={async (request) => {
          const updated = await updateTask.mutateAsync({ id, request })
          showToast(`"${updated.title}" was saved.`, 'success')
          navigate(paths.admin.taskDetail(id), { replace: true, state: detailState })
        }}
      />
    )
  }

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col gap-6">
      <PageHeader
        eyebrow={
          <Link
            to={paths.admin.taskDetail(id)}
            state={detailState}
            className="inline-flex items-center gap-1 text-sm text-text-muted hover:text-text"
          >
            <ArrowLeft aria-hidden="true" className="size-4" />
            Back to task
          </Link>
        }
        title="Edit task"
        description="Status is changed from the task page, not here."
      />
      {content}
    </div>
  )
}
