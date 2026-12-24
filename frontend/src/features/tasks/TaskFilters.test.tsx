import { act, fireEvent, screen, waitFor } from '@testing-library/react'
import { mockGet } from '../../test/mockApi'
import { renderWithProviders } from '../../test/renderWithProviders'
import { TaskFilters } from './TaskFilters'
import { useTaskListQuery } from './useTaskListQuery'

function FiltersWithUrl() {
  const { query, setFilter, setSearch, clearFilters } = useTaskListQuery()
  return (
    <TaskFilters
      query={query}
      onFilterChange={setFilter}
      onSearchChange={setSearch}
      onClear={clearFilters}
    />
  )
}

function renderFilters(initialEntry = '/tasks') {
  mockGet()
  return renderWithProviders(<FiltersWithUrl />, { path: '/tasks', initialEntry })
}

const searchBox = () => screen.getByLabelText('Search')

describe('TaskFilters', () => {
  afterEach(() => vi.restoreAllMocks())

  it('writes the search to the URL after typing stops, replacing the history entry', async () => {
    const { router } = renderFilters('/tasks?status=Pending&page=3')

    fireEvent.change(searchBox(), { target: { value: 'report' } })
    expect(router.state.location.search).toBe('?status=Pending&page=3')

    await waitFor(() => expect(router.state.location.search).toBe('?search=report&status=Pending'))
    expect(router.state.historyAction).toBe('REPLACE')
  })

  it('keeps what is in the box when its own search reaches the URL', async () => {
    const { router } = renderFilters()

    fireEvent.change(searchBox(), { target: { value: 'quarterly report ' } })
    await waitFor(() => expect(router.state.location.search).toBe('?search=quarterly+report'))

    // The trailing space is still there, so the user can keep typing the next word.
    expect(searchBox()).toHaveValue('quarterly report ')
  })

  it('shows the search from the URL when back or forward changes it', async () => {
    const { router } = renderFilters('/tasks?search=alpha')
    expect(searchBox()).toHaveValue('alpha')

    await act(() => router.navigate('/tasks?search=beta'))
    expect(searchBox()).toHaveValue('beta')

    await act(() => router.navigate(-1))
    expect(searchBox()).toHaveValue('alpha')
  })

  it('empties the box when filters are cleared, even with a search still waiting to be sent', async () => {
    const { router } = renderFilters('/tasks?priority=High')

    fireEvent.change(searchBox(), { target: { value: 'pending text' } })
    fireEvent.click(screen.getByRole('button', { name: 'Clear filters' }))

    expect(searchBox()).toHaveValue('')
    expect(router.state.location.search).toBe('')
    // The cancelled search must not arrive later and bring the filter back.
    await new Promise((resolve) => setTimeout(resolve, 400))
    expect(router.state.location.search).toBe('')
  })

  it('adds a filter as a new history entry and returns to page 1', async () => {
    const { router } = renderFilters('/tasks?page=2')

    // The category options arrive from GET /api/categories.
    await screen.findByRole('option', { name: 'Study' })
    fireEvent.change(screen.getByLabelText('Category'), {
      target: { value: 'c0000000-0000-4000-8000-000000000002' },
    })

    expect(router.state.location.search).toBe('?categoryId=c0000000-0000-4000-8000-000000000002')
    expect(router.state.historyAction).toBe('PUSH')
  })
})
