import { Pencil, Trash2 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { buttonClasses } from '../../components/ui/styles'
import { paths } from '../../routes/paths'
import type { Task } from '../../types/task'

interface TaskRowActionsProps {
  task: Pick<Task, 'id' | 'title'>
  onDelete: () => void
  /** Where the edit page's Back and Cancel return to, e.g. the list with its filters. */
  returnTo: string
}

/** Admin-only edit and delete buttons for one task in the list. */
export function TaskRowActions({ task, onDelete, returnTo }: TaskRowActionsProps) {
  return (
    <div className="flex items-center justify-end gap-1">
      <Link
        to={paths.admin.editTask(task.id)}
        state={{ from: returnTo }}
        aria-label={`Edit ${task.title}`}
        title="Edit"
        className={buttonClasses('ghost', 'sm', 'w-8 px-0')}
      >
        <Pencil aria-hidden="true" className="size-4" />
      </Link>
      <button
        type="button"
        onClick={onDelete}
        aria-label={`Delete ${task.title}`}
        title="Delete"
        className={buttonClasses('ghost', 'sm', 'w-8 px-0 hover:text-danger')}
      >
        <Trash2 aria-hidden="true" className="size-4" />
      </button>
    </div>
  )
}
