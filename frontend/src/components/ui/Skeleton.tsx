import { cn } from '../../utils/cn'

/** A placeholder block; size it with `className`. Hidden from assistive technology. */
export function Skeleton({ className }: { className?: string }) {
  return (
    <div aria-hidden="true" className={cn('animate-pulse rounded-sm bg-surface-2', className)} />
  )
}
