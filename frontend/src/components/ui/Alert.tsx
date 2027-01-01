import { CircleAlert, Info } from 'lucide-react'
import type { ReactNode } from 'react'
import { cn } from '../../utils/cn'

interface AlertProps {
  tone?: 'danger' | 'info'
  children: ReactNode
  className?: string
}

/** An inline message inside a form or page, such as a submit error that belongs to no single field. */
export function Alert({ tone = 'danger', children, className }: AlertProps) {
  const Icon = tone === 'danger' ? CircleAlert : Info
  return (
    <div
      role={tone === 'danger' ? 'alert' : 'status'}
      className={cn(
        'flex gap-2 rounded-sm border px-4 py-2 text-sm',
        tone === 'danger'
          ? 'border-danger/30 bg-danger/5 text-danger'
          : 'border-primary/30 bg-primary/5 text-text',
        className,
      )}
    >
      <Icon aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
      <div className="min-w-0">{children}</div>
    </div>
  )
}
