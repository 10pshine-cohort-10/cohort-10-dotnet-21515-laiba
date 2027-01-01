import { fireEvent, render, screen } from '@testing-library/react'
import { Pagination } from './Pagination'

function renderPagination(page: number, totalCount: number, onPageChange = vi.fn()) {
  const pageSize = 10
  render(
    <Pagination
      page={page}
      pageSize={pageSize}
      totalCount={totalCount}
      totalPages={Math.ceil(totalCount / pageSize)}
      onPageChange={onPageChange}
      itemLabel="tasks"
    />,
  )
  return onPageChange
}

function summary() {
  return screen.getByText(/^Showing/).textContent
}

describe('Pagination', () => {
  it('shows the range of the current page', () => {
    renderPagination(2, 25)

    expect(summary()).toBe('Showing 11–20 of 25 tasks')
    expect(screen.getByText('Page 2 of 3')).toBeInTheDocument()
  })

  it('ends the range of the last page at the total', () => {
    renderPagination(3, 25)

    expect(summary()).toBe('Showing 21–25 of 25 tasks')
    expect(screen.getByRole('button', { name: 'Next' })).toBeDisabled()
  })

  it('shows an empty range, not "21–11", for a page past the last one', () => {
    renderPagination(3, 11)

    expect(summary()).toBe('Showing 0 of 11 tasks')
  })

  it('keeps the requested page past the last one, and Previous enabled to go back', () => {
    const onPageChange = renderPagination(3, 11)

    expect(screen.getByText('Page 3 of 2')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Next' })).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Previous' }))

    expect(onPageChange).toHaveBeenCalledWith(2)
  })

  it('shows an empty range when there is nothing at all', () => {
    renderPagination(1, 0)

    expect(summary()).toBe('Showing 0 of 0 tasks')
    expect(screen.getByText('Page 1 of 1')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Previous' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Next' })).toBeDisabled()
  })
})
