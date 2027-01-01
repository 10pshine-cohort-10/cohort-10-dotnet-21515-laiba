import { Cell, Pie, PieChart } from 'recharts'
import { TASK_STATUSES } from '../../types/task'
import { STATUS_LABELS } from '../tasks/taskLabels'
import { STATUS_COLORS } from './chartColors'
import { percent, type TaskSummary } from './taskStats'

const SIZE = 168

/** A donut of tasks by status, with a legend that carries the same figures as text. */
export function StatusChart({ summary }: { summary: TaskSummary }) {
  const data = TASK_STATUSES.map((status) => ({
    status,
    name: STATUS_LABELS[status],
    value: summary.byStatus[status],
  }))

  return (
    <div className="flex flex-col items-center gap-6 sm:flex-row sm:items-center">
      {/* The legend below says the same, so the drawing itself is hidden from screen readers. */}
      <div aria-hidden="true" className="relative shrink-0" style={{ width: SIZE, height: SIZE }}>
        <PieChart width={SIZE} height={SIZE}>
          <Pie
            data={summary.total === 0 ? [{ name: 'None', value: 1 }] : data}
            dataKey="value"
            nameKey="name"
            innerRadius={58}
            outerRadius={80}
            paddingAngle={summary.total === 0 ? 0 : 2}
            stroke="none"
            isAnimationActive={false}
          >
            {summary.total === 0 ? (
              <Cell fill="var(--color-surface-2)" />
            ) : (
              data.map((entry) => <Cell key={entry.status} fill={STATUS_COLORS[entry.status]} />)
            )}
          </Pie>
        </PieChart>
        <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center">
          <span className="font-heading text-2xl font-semibold text-text tabular-nums">
            {summary.total}
          </span>
          <span className="text-xs text-text-muted">tasks</span>
        </div>
      </div>
      <ul aria-label="Tasks by status" className="flex w-full flex-col gap-3">
        {data.map((entry) => (
          <li key={entry.status} className="flex items-center justify-between gap-4 text-sm">
            <span className="flex items-center gap-2 text-text">
              <span
                aria-hidden="true"
                className="size-2.5 rounded-full"
                style={{ backgroundColor: STATUS_COLORS[entry.status] }}
              />
              {entry.name}
            </span>
            <span className="text-text-muted tabular-nums">
              <span className="font-medium text-text">{entry.value}</span> ·{' '}
              {percent(entry.value, summary.total)}
            </span>
          </li>
        ))}
      </ul>
    </div>
  )
}
