import { ArrowLeft } from 'lucide-react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { useToast } from '../components/ui/toastContext'
import { useCreateTask } from '../features/tasks/api'
import { TaskForm } from '../features/tasks/TaskForm'
import { PageHeader } from '../layouts/PageHeader'
import { paths, returnPath } from '../routes/paths'

export function NewTaskPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const { showToast } = useToast()
  const createTask = useCreateTask()
  const backTo = returnPath(location.state, paths.admin.tasks)

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col gap-6">
      <PageHeader
        eyebrow={
          <Link
            to={backTo}
            className="inline-flex items-center gap-1 text-sm text-text-muted hover:text-text"
          >
            <ArrowLeft aria-hidden="true" className="size-4" />
            Back
          </Link>
        }
        title="Create task"
        description="Describe the work and assign it to a team member. New tasks start as Pending; the assignee then keeps the status up to date."
      />
      <TaskForm
        submitLabel="Create task"
        defaultAssigneeId={searchParams.get('assignee') ?? undefined}
        onCancel={() => navigate(backTo)}
        onSubmit={async (request) => {
          const task = await createTask.mutateAsync(request)
          showToast(`"${task.title}" was created.`, 'success')
          // Replace the form in history, so Back from the new task returns to where the user came from.
          navigate(paths.admin.taskDetail(task.id), { replace: true, state: { from: backTo } })
        }}
      />
    </div>
  )
}
