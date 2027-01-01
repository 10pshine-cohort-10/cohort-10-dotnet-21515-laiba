import { LinkIcon } from 'lucide-react'
import type { ReactNode } from 'react'

interface LinkProblemProps {
  title: string
  children: ReactNode
  action: ReactNode
}

/** Shown when an emailed link is incomplete, expired or already used. */
export function LinkProblem({ title, children, action }: LinkProblemProps) {
  return (
    <div role="alert" className="flex flex-col items-center text-center">
      <span className="flex size-12 items-center justify-center rounded-full bg-danger/10 text-danger">
        <LinkIcon aria-hidden="true" className="size-6" />
      </span>
      <h1 className="mt-4 font-heading text-xl font-semibold text-text">{title}</h1>
      <p className="mt-2 text-sm text-text-muted">{children}</p>
      <div className="mt-6">{action}</div>
    </div>
  )
}
