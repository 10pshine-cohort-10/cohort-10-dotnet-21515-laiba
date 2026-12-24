import { ChevronLeft, ChevronRight } from 'lucide-react'
import { Button } from './Button'

interface PaginationProps {
  page: number
  totalPages: number
  totalCount: number
  pageSize: number
  onPageChange: (page: number) => void
  /** Disables the buttons while the next page loads. */
  disabled?: boolean
  itemLabel?: string
}

export function Pagination({
  page,
  totalPages,
  totalCount,
  pageSize,
  onPageChange,
  disabled = false,
  itemLabel = 'items',
}: PaginationProps) {
  const start = (page - 1) * pageSize + 1
  // A page past the last one (for example, after the final item of the last page was deleted) shows no rows.
  const hasRows = totalCount > 0 && start <= totalCount
  const last = Math.min(page * pageSize, totalCount)

  return (
    <nav aria-label="Pagination" className="flex flex-wrap items-center justify-between gap-4">
      <p className="text-sm text-text-muted">
        {hasRows ? (
          <>
            Showing <span className="font-medium text-text">{start}</span>–
            <span className="font-medium text-text">{last}</span> of{' '}
          </>
        ) : (
          <>
            Showing <span className="font-medium text-text">0</span> of{' '}
          </>
        )}
        <span className="font-medium text-text">{totalCount}</span> {itemLabel}
      </p>
      <div className="flex items-center gap-2">
        <Button
          variant="secondary"
          size="sm"
          icon={<ChevronLeft aria-hidden="true" className="size-4" />}
          onClick={() => onPageChange(page - 1)}
          disabled={disabled || page <= 1}
        >
          Previous
        </Button>
        <span className="px-2 text-sm text-text-muted">
          Page {page} of {Math.max(totalPages, 1)}
        </span>
        <Button
          variant="secondary"
          size="sm"
          onClick={() => onPageChange(page + 1)}
          disabled={disabled || page >= totalPages}
        >
          Next
          <ChevronRight aria-hidden="true" className="size-4" />
        </Button>
      </div>
    </nav>
  )
}
