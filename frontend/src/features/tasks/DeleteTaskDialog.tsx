import { toApiError } from '../../api/errors'
import { ConfirmDialog } from '../../components/ui/ConfirmDialog'
import { useToast } from '../../components/ui/toastContext'
import type { Task } from '../../types/task'
import { useDeleteTask } from './api'

interface DeleteTaskDialogProps {
  /** The task to delete; `null` keeps the dialog closed. */
  task: Pick<Task, 'id' | 'title'> | null
  onClose: () => void
  onDeleted?: () => void
}

/** Admin only: confirms, then permanently deletes a task. */
export function DeleteTaskDialog({ task, onClose, onDeleted }: DeleteTaskDialogProps) {
  const { showToast } = useToast()
  const deleteTask = useDeleteTask()

  const confirm = () => {
    if (!task) {
      return
    }
    deleteTask.mutate(task.id, {
      onSuccess: () => {
        showToast(`"${task.title}" was deleted.`, 'success')
        onClose()
        onDeleted?.()
      },
      onError: (error) => {
        const apiError = toApiError(error)
        onClose()
        if (apiError.status === 404) {
          showToast('This task had already been deleted.', 'info')
          onDeleted?.()
        } else {
          showToast(apiError.message, 'error')
        }
      },
    })
  }

  return (
    <ConfirmDialog
      open={task !== null}
      title="Delete task?"
      confirmLabel="Delete task"
      onConfirm={confirm}
      onCancel={onClose}
      pending={deleteTask.isPending}
    >
      <p>
        <span className="font-medium text-text">{task?.title}</span> will be permanently deleted.
        This cannot be undone.
      </p>
    </ConfirmDialog>
  )
}
