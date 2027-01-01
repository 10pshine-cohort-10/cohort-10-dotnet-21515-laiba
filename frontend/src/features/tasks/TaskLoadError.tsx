import { FileQuestion, ShieldX } from 'lucide-react'
import { Link } from 'react-router-dom'
import type { ApiError } from '../../api/errors'
import { EmptyState } from '../../components/ui/EmptyState'
import { ErrorState } from '../../components/ui/ErrorState'
import { buttonClasses } from '../../components/ui/styles'

interface TaskLoadErrorProps {
  error: ApiError
  onRetry: () => void
  retrying: boolean
  backTo: string
}

/**
 * Why a single task could not be shown. The backend answers 404 both for a task that does not exist and for
 * one that is not assigned to the calling User, so the message covers both.
 */
export function TaskLoadError({ error, onRetry, retrying, backTo }: TaskLoadErrorProps) {
  const back = (
    <Link to={backTo} className={buttonClasses('secondary')}>
      Back to tasks
    </Link>
  )

  if (error.status === 404) {
    return (
      <EmptyState
        icon={<FileQuestion />}
        title="Task not found"
        description="It may have been deleted, or it is not assigned to you."
        action={back}
      />
    )
  }

  if (error.status === 403) {
    return (
      <EmptyState
        icon={<ShieldX />}
        title="You don't have access to this task"
        description={error.message}
        action={back}
      />
    )
  }

  return (
    <ErrorState
      title="The task could not be loaded"
      message={error.message}
      onRetry={onRetry}
      retrying={retrying}
    />
  )
}
