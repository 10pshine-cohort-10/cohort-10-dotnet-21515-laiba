import { Alert } from '../../components/ui/Alert'
import type { TaskOverview } from '../tasks/api'

/** Says so when the figures are based on only part of the tasks. */
export function OverviewLimitNotice({ overview }: { overview: TaskOverview }) {
  if (overview.totalCount <= overview.tasks.length) {
    return null
  }
  return (
    <Alert tone="info">
      These figures cover the first {overview.tasks.length.toLocaleString()} of{' '}
      {overview.totalCount.toLocaleString()} tasks (earliest due dates first). The task list always
      shows every task.
    </Alert>
  )
}
