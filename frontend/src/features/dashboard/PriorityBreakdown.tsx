import type { TaskPriority } from '../../types/task'
import { cn } from '../../utils/cn'
import { PRIORITY_LABELS } from '../tasks/taskLabels'
import { PRIORITY_BAR_CLASSES } from './chartColors'
import { percent, type TaskSummary } from './taskStats'

const ORDER: TaskPriority[] = ['High', 'Medium', 'Low']

/** Tasks by priority as horizontal bars. The figures are in the text; the bars only illustrate them. */
export function PriorityBreakdown({ summary }: { summary: TaskSummary }) {
  return (
    <ul aria-label="Tasks by priority" className="flex flex-col gap-5">
      {ORDER.map((priority) => {
        const count = summary.byPriority[priority]
        const share = summary.total === 0 ? 0 : (count / summary.total) * 100
        return (
          <li key={priority} className="flex flex-col gap-2">
            <div className="flex items-center justify-between text-sm">
              <span className="text-text">{PRIORITY_LABELS[priority]}</span>
              <span className="text-text-muted tabular-nums">
                <span className="font-medium text-text">{count}</span> ·{' '}
                {percent(count, summary.total)}
              </span>
            </div>
            <div aria-hidden="true" className="h-2 overflow-hidden rounded-full bg-surface-2">
              <div
                className={cn('h-full rounded-full', PRIORITY_BAR_CLASSES[priority])}
                style={{ width: `${share}%` }}
              />
            </div>
          </li>
        )
      })}
    </ul>
  )
}
