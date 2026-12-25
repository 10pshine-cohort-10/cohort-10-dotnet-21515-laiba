import { CircleCheck } from 'lucide-react'
import type { ReactNode } from 'react'

interface LinkSuccessProps {
  title: string
  children: ReactNode
  action: ReactNode
}

/** Shown when an emailed link did its job. */
export function LinkSuccess({ title, children, action }: LinkSuccessProps) {
  return (
    <div role="status" className="flex flex-col items-center text-center">
      <span className="flex size-12 items-center justify-center rounded-full bg-success/15 text-success">
        <CircleCheck aria-hidden="true" className="size-6" />
      </span>
      <h1 className="mt-4 font-heading text-xl font-semibold text-text">{title}</h1>
      <p className="mt-2 text-sm text-text-muted">{children}</p>
      <div className="mt-6">{action}</div>
    </div>
  )
}
