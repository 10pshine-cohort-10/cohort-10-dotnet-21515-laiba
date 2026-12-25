import { act, fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { categories, ok } from '../test/mockApi'
import { adminUser, makeTask, renderWithProviders } from '../test/renderWithProviders'
import type { PagedResult } from '../types/api'
import type { Task, TaskQuery } from '../types/task'
import { taskKeys } from '../features/tasks/queryKeys'
import { parseTaskQuery } from '../features/tasks/taskSearchParams'
import { AdminTasksPage } from './AdminTasksPage'

function page(items: Task[], overrides: Partial<PagedResult<Task>> = {}): PagedResult<Task> {
  return {
    items,
    page: 1,
    pageSize: 20,
    totalCount: items.length,
    totalPages: items.length ? 1 : 0,
    ...overrides,
  }
}

/** Answers GET /api/categories, and GET /api/tasks with `tasks` (a value, or a function of the request). */
function mockGet(tasks: PagedResult<Task> | ApiError | ((query: TaskQuery) => PagedResult<Task>)) {
  return vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
    if (url === '/api/categories') {
      return ok(categories)
    }
    if (url === '/api/tasks') {
      if (tasks instanceof ApiError) {
        throw tasks
      }
      return ok(typeof tasks === 'function' ? tasks(config?.params as TaskQuery) : tasks)
    }
    throw new Error(`Unexpected GET ${url}`)
  })
}

function renderTasksPage(initialEntry = '/admin/tasks') {
  return renderWithProviders(<AdminTasksPage />, {
    user: adminUser,
    path: '/admin/tasks',
    initialEntry,
  })
}

describe('AdminTasksPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('lists tasks with their status, priority, due date and assignee for an Admin', async () => {
    mockGet(page([makeTask()]))
    renderTasksPage()

    const row = (await screen.findByRole('link', { name: 'Write report' })).closest('tr')!
    expect(within(row).getByLabelText('Status of Write report')).toHaveValue('Pending')
    expect(within(row).getByText('High')).toBeInTheDocument()
    expect(within(row).getByText('Uma User')).toBeInTheDocument()
    expect(within(row).getByRole('link', { name: 'Edit Write report' })).toBeInTheDocument()
    expect(within(row).getByRole('button', { name: 'Delete Write report' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Create task' })).toHaveAttribute(
      'href',
      '/admin/tasks/new',
    )
    expect(screen.getByRole('link', { name: 'Write report' })).toHaveAttribute(
      'href',
      `/admin/tasks/${makeTask().id}`,
    )
  })

  it('marks an overdue task', async () => {
    mockGet(page([makeTask({ dueDate: '2020-01-15', status: 'InProgress' })]))
    renderTasksPage()

    expect(await screen.findByText('(overdue)')).toBeInTheDocument()
  })

  it('sends the filters from the URL to the API', async () => {
    const get = mockGet(page([makeTask()]))
    renderTasksPage('/admin/tasks?status=Completed&search=report&page=2')

    await screen.findByRole('link', { name: 'Write report' })
    expect(get).toHaveBeenCalledWith('/api/tasks', {
      params: { page: 2, pageSize: 20, search: 'report', status: 'Completed' },
    })
    expect(screen.getByLabelText('Status')).toHaveValue('Completed')
    expect(screen.getByLabelText('Search')).toHaveValue('report')
  })

  it('writes a filter change to the URL and returns to page 1', async () => {
    mockGet(page([makeTask()]))
    const { router } = renderTasksPage('/admin/tasks?page=3&search=report')

    await screen.findByRole('link', { name: 'Write report' })
    fireEvent.change(screen.getByLabelText('Priority'), { target: { value: 'Low' } })

    expect(router.state.location.search).toBe('?search=report&priority=Low')
  })

  it('moves between pages', async () => {
    mockGet(({ page: requested }) =>
      page([makeTask({ title: `Task on page ${requested}` })], {
        page: requested,
        totalCount: 45,
        totalPages: 3,
      }),
    )
    const { router } = renderTasksPage()

    await screen.findByText('Task on page 1')
    fireEvent.click(screen.getByRole('button', { name: 'Next' }))

    expect(await screen.findByText('Task on page 2')).toBeInTheDocument()
    expect(router.state.location.search).toBe('?page=2')
    expect(screen.getByText('Page 2 of 3')).toBeInTheDocument()
  })

  it('keeps the filters of the page Back returns to when it moves that page back into range', async () => {
    let completedPages = 10
    mockGet(({ page: requested, status }) =>
      status === 'Completed'
        ? page([makeTask({ title: `Completed task ${requested}`, status: 'Completed' })], {
            page: requested,
            totalCount: completedPages * 20,
            totalPages: completedPages,
          })
        : page([makeTask({ title: 'Pending task' })]),
    )
    const { router, queryClient } = renderTasksPage('/admin/tasks?status=Completed&page=9')
    await screen.findByText('Completed task 9')
    await act(() => router.navigate('/admin/tasks?status=Pending'))
    await screen.findByText('Pending task')
    // Meanwhile most completed tasks were deleted: the cached page 9 now lies past the last page, so the list
    // corrects the page in the same render that Back produces.
    completedPages = 2
    queryClient.setQueryData(
      taskKeys.list(parseTaskQuery(new URLSearchParams('status=Completed&page=9'))),
      page([], { page: 9, totalCount: 40, totalPages: 2 }),
    )

    await act(() => router.navigate(-1))

    await vi.waitFor(() => expect(router.state.location.search).toBe('?status=Completed&page=2'))
    expect(await screen.findByText('Completed task 2')).toBeInTheDocument()
    expect(screen.getByLabelText('Status')).toHaveValue('Completed')
  })

  it('shows an empty state when there are no tasks', async () => {
    mockGet(page([]))
    renderTasksPage()

    expect(await screen.findByText('No tasks yet')).toBeInTheDocument()
  })

  it('offers to clear filters when nothing matches', async () => {
    mockGet(page([]))
    const { router } = renderTasksPage('/admin/tasks?status=Completed')

    const emptyState = (await screen.findByText('No tasks match these filters')).parentElement!
    fireEvent.click(within(emptyState).getByRole('button', { name: 'Clear filters' }))

    expect(router.state.location.search).toBe('')
  })

  it('shows an error with a working retry', async () => {
    const get = mockGet(
      new ApiError({ status: 500, message: 'Something went wrong. Please try again.' }),
    )
    renderTasksPage()

    expect(await screen.findByText('Tasks could not be loaded')).toBeInTheDocument()
    get.mockImplementation(async (url) =>
      url === '/api/categories' ? ok(categories) : ok(page([makeTask()])),
    )
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByRole('link', { name: 'Write report' })).toBeInTheDocument()
  })

  it('updates a status from the list', async () => {
    mockGet(page([makeTask()]))
    const patch = vi
      .spyOn(apiClient, 'patch')
      .mockResolvedValue(ok(makeTask({ status: 'Completed' })))
    renderTasksPage()

    fireEvent.change(await screen.findByLabelText('Status of Write report'), {
      target: { value: 'Completed' },
    })

    expect(await screen.findByText('"Write report" is now Completed.')).toBeInTheDocument()
    expect(patch).toHaveBeenCalledWith(`/api/tasks/${makeTask().id}/status`, {
      status: 'Completed',
    })
  })

  it('asks before deleting and deletes on confirmation', async () => {
    mockGet(page([makeTask()]))
    const remove = vi.spyOn(apiClient, 'delete').mockResolvedValue(ok(undefined))
    renderTasksPage()

    fireEvent.click(await screen.findByRole('button', { name: 'Delete Write report' }))
    const dialog = screen.getByRole('dialog', { name: 'Delete task?' })
    expect(remove).not.toHaveBeenCalled()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Delete task' }))

    expect(await screen.findByText('"Write report" was deleted.')).toBeInTheDocument()
    expect(remove).toHaveBeenCalledWith(`/api/tasks/${makeTask().id}`)
  })
})
