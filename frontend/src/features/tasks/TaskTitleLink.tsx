import { Link } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { taskDetailPath } from '../../routes/paths'
import type { Task } from '../../types/task'

/** Opens a task's detail page, remembering the list (with its filters) to return to. */
export function TaskTitleLink({
  task,
  returnTo,
}: {
  task: Pick<Task, 'id' | 'title'>
  returnTo: string
}) {
  const { isAdmin } = useAuth()
  return (
    <Link
      to={taskDetailPath(task.id, isAdmin)}
      state={{ from: returnTo }}
      className="font-medium text-text hover:text-primary hover:underline focus-visible:text-primary"
    >
      {task.title}
    </Link>
  )
}
