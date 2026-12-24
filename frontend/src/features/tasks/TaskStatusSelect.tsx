import { useQueryClient } from '@tanstack/react-query'
import { ChevronDown } from 'lucide-react'
import { toApiError } from '../../api/errors'
import { useToast } from '../../components/ui/toastContext'
import { TASK_STATUSES, type Task, type TaskStatus } from '../../types/task'
import { cn } from '../../utils/cn'
import { useUpdateTaskStatus } from './api'
import { taskKeys } from './queryKeys'
import { STATUS_LABELS, STATUS_TONES } from './taskLabels'

const dotClasses = {
  warning: 'bg-warning',
  primary: 'bg-primary',
  success: 'bg-success',
  neutral: 'bg-text-muted',
  danger: 'bg-danger',
} as const

interface TaskStatusSelectProps {
  task: Pick<Task, 'id' | 'title' | 'status'>
  className?: string
}

/** Changes a task's status in place. Only render it for users allowed to (see `canChangeStatus`). */
export function TaskStatusSelect({ task, className }: TaskStatusSelectProps) {
  const queryClient = useQueryClient()
  const { showToast } = useToast()
  const updateStatus = useUpdateTaskStatus()

  const change = (status: TaskStatus) => {
    updateStatus.mutate(
      { id: task.id, status },
      {
        onSuccess: (updated) =>
          showToast(`"${updated.title}" is now ${STATUS_LABELS[updated.status]}.`, 'success'),
        onError: (error) => {
          const apiError = toApiError(error)
          if (apiError.status === 404) {
            // Deleted, or no longer assigned to this user: refresh so it disappears from the list.
            showToast('This task no longer exists or is no longer assigned to you.', 'error')
            void queryClient.invalidateQueries({ queryKey: taskKeys.all })
          } else {
            showToast(apiError.message, 'error')
          }
        },
      },
    )
  }

  // While saving, show the requested status so the control does not jump back.
  const status = updateStatus.isPending ? updateStatus.variables.status : task.status

  return (
    <span className={cn('relative inline-flex items-center', className)}>
      <span
        aria-hidden="true"
        className={cn(
          'pointer-events-none absolute left-2 size-2 rounded-full',
          dotClasses[STATUS_TONES[status]],
        )}
      />
      <select
        aria-label={`Status of ${task.title}`}
        value={status}
        disabled={updateStatus.isPending}
        onChange={(event) => {
          const next = TASK_STATUSES.find((option) => option === event.target.value)
          if (next) {
            change(next)
          }
        }}
        className="h-8 cursor-pointer appearance-none rounded-sm border border-border bg-surface pr-8 pl-6 text-sm text-text transition-colors duration-150 hover:bg-surface-2 focus:border-primary focus:outline-2 focus:outline-primary/30 disabled:cursor-wait disabled:opacity-60"
      >
        {TASK_STATUSES.map((option) => (
          <option key={option} value={option}>
            {STATUS_LABELS[option]}
          </option>
        ))}
      </select>
      <ChevronDown
        aria-hidden="true"
        className="pointer-events-none absolute right-2 size-4 text-text-muted"
      />
    </span>
  )
}
