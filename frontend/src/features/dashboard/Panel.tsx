import { useId, type ReactNode } from 'react'
import { Card } from '../../components/ui/Card'
import { cn } from '../../utils/cn'

interface PanelProps {
  title: string
  description?: string
  /** Shown at the right of the heading, e.g. a "View all" link. */
  action?: ReactNode
  className?: string
  /** Removes the body padding, for tables that run edge to edge. */
  flush?: boolean
  children: ReactNode
}

/** A titled dashboard section. */
export function Panel({ title, description, action, className, flush, children }: PanelProps) {
  const headingId = useId()
  return (
    <Card role="region" aria-labelledby={headingId} className={cn('flex flex-col', className)}>
      <div className="flex items-start justify-between gap-4 border-b border-border px-5 py-4">
        <div className="min-w-0">
          <h2 id={headingId} className="text-sm font-semibold text-text">
            {title}
          </h2>
          {description && <p className="mt-0.5 text-xs text-text-muted">{description}</p>}
        </div>
        {action && <div className="shrink-0">{action}</div>}
      </div>
      <div className={cn('flex-1', !flush && 'p-5')}>{children}</div>
    </Card>
  )
}
