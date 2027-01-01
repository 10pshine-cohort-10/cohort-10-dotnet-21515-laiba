import type { LucideIcon } from 'lucide-react'
import { Link } from 'react-router-dom'
import { Card } from '../../components/ui/Card'
import { cn } from '../../utils/cn'

export type StatTone = 'neutral' | 'primary' | 'warning' | 'success' | 'danger'

const iconTones: Record<StatTone, string> = {
  neutral: 'bg-surface-2 text-text-muted',
  primary: 'bg-primary/10 text-primary',
  warning: 'bg-warning/15 text-accent',
  success: 'bg-success/10 text-success',
  danger: 'bg-danger/10 text-danger',
}

interface StatCardProps {
  label: string
  value: number
  icon: LucideIcon
  tone?: StatTone
  /** A short line under the figure, e.g. what it counts. */
  description?: string
  /** Makes the whole card a link, e.g. to the task list filtered to this figure. */
  to?: string
  /** The link's accessible name, e.g. "View pending tasks". Defaults to "View" plus the label. */
  linkLabel?: string
}

/** One headline figure. */
export function StatCard({
  label,
  value,
  icon: Icon,
  tone = 'neutral',
  description,
  to,
  linkLabel = `View ${label.toLowerCase()}`,
}: StatCardProps) {
  const body = (
    <>
      <div className="flex items-start justify-between gap-2">
        <p className="text-sm font-medium text-text-muted">{label}</p>
        <span
          aria-hidden="true"
          className={cn('flex size-8 items-center justify-center rounded-sm', iconTones[tone])}
        >
          <Icon className="size-4" />
        </span>
      </div>
      <p className="mt-2 font-heading text-3xl font-semibold tracking-tight text-text tabular-nums">
        {value.toLocaleString()}
      </p>
      {description && <p className="mt-1 text-xs text-text-muted">{description}</p>}
    </>
  )

  return (
    // A named group, so a screen reader announces "Pending: 4" as one figure.
    <Card
      role="group"
      aria-label={`${label}: ${value.toLocaleString()}`}
      className="relative p-5 transition-colors duration-150 has-[a:hover]:border-primary/40"
    >
      {to ? (
        <Link
          to={to}
          aria-label={linkLabel}
          className="block focus-visible:outline-none after:absolute after:inset-0 after:rounded-md focus-visible:after:outline-2 focus-visible:after:outline-primary"
        >
          {body}
        </Link>
      ) : (
        body
      )}
    </Card>
  )
}
