import { RotateCw, TriangleAlert } from 'lucide-react'
import { Button } from './Button'
import { EmptyState } from './EmptyState'

interface ErrorStateProps {
  title?: string
  message: string
  onRetry?: () => void
  retrying?: boolean
  className?: string
}

export function ErrorState({
  title = 'Something went wrong',
  message,
  onRetry,
  retrying = false,
  className,
}: ErrorStateProps) {
  return (
    <div role="alert" className={className}>
      <EmptyState
        icon={<TriangleAlert className="text-danger" />}
        title={title}
        description={message}
        action={
          onRetry && (
            <Button
              variant="secondary"
              icon={<RotateCw className="size-4" />}
              loading={retrying}
              onClick={onRetry}
            >
              Try again
            </Button>
          )
        }
      />
    </div>
  )
}
