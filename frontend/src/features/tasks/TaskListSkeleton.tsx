import { Skeleton } from '../../components/ui/Skeleton'

const ROWS = 6

export function TaskListSkeleton() {
  return (
    <div role="status" aria-label="Loading tasks" className="divide-y divide-border">
      {Array.from({ length: ROWS }, (_, index) => (
        <div key={index} className="flex flex-col gap-2 p-4 md:flex-row md:items-center md:gap-6">
          <div className="flex flex-1 flex-col gap-2">
            <Skeleton className="h-4 w-2/3 md:w-1/2" />
            <Skeleton className="h-3 w-24" />
          </div>
          <Skeleton className="h-8 w-32" />
          <Skeleton className="h-6 w-20" />
          <Skeleton className="h-4 w-28" />
        </div>
      ))}
    </div>
  )
}
