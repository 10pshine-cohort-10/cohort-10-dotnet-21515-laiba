import { LoaderCircle } from 'lucide-react'
import { cn } from '../../utils/cn'

interface SpinnerProps {
  size?: 'sm' | 'md'
  label?: string
  className?: string
}

export function Spinner({ size = 'md', label = 'Loading', className }: SpinnerProps) {
  return (
    <span role="status" className={cn('inline-flex items-center', className)}>
      <LoaderCircle
        aria-hidden="true"
        className={cn('animate-spin text-primary', size === 'sm' ? 'size-4' : 'size-6')}
      />
      <span className="sr-only">{label}</span>
    </span>
  )
}
