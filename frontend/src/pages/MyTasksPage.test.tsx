import { fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { categories, ok } from '../test/mockApi'
import { makeTask, normalUser, renderWithProviders } from '../test/renderWithProviders'
import type { PagedResult } from '../types/api'
import type { Task } from '../types/task'
import { MyTasksPage } from './MyTasksPage'

const tasks = [
  makeTask({ id: 'd0000000-0000-4000-8000-000000000001', title: 'Write report' }),
  makeTask({
    id: 'd0000000-0000-4000-8000-000000000002',
    title: 'Review budget',
    status: 'InProgress',
    dueDate: '2020-03-01',
  }),
  makeTask({
    id: 'd0000000-0000-4000-8000-000000000003',
    title: 'Book venue',
    status: 'Completed',
  }),
]

function paged(items: Task[]): PagedResult<Task> {
  return {
    items,
    page: 1,
    pageSize: 20,
    totalCount: items.length,
    totalPages: items.length ? 1 : 0,
  }
}

function mockApi(items: Task[] = tasks) {
  return vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
    if (url === '/api/categories') return ok(categories)
    if (url === '/api/tasks') return ok(paged(items))
    throw new Error(`Unexpected GET ${url}`)
  })
}

function renderMyTasks(initialEntry = '/my-tasks') {
  return renderWithProviders(<MyTasksPage />, { user: normalUser, path: '/my-tasks', initialEntry })
}

describe('MyTasksPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('greets the member and summarises the tasks assigned to them', async () => {
    mockApi()
    renderMyTasks()

    expect(screen.getByRole('heading', { name: 'Welcome back, Uma' })).toBeInTheDocument()
    expect(await screen.findByRole('group', { name: 'Assigned to me: 3' })).toBeInTheDocument()
    expect(screen.getByRole('group', { name: 'Pending: 1' })).toBeInTheDocument()
    expect(screen.getByRole('group', { name: 'In progress: 1' })).toBeInTheDocument()
    expect(screen.getByRole('group', { name: 'Completed: 1' })).toBeInTheDocument()
    expect(screen.getByRole('group', { name: 'Overdue: 1' })).toBeInTheDocument()
  })

  it('lists their tasks with status controls and no Admin actions', async () => {
    const get = mockApi()
    renderMyTasks()

    const row = (await screen.findByRole('link', { name: 'Write report' })).closest('tr')!
    expect(within(row).getByLabelText('Status of Write report')).toBeInTheDocument()
    expect(within(row).getByText('Work')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Write report' })).toHaveAttribute(
      'href',
      `/my-tasks/${tasks[0].id}`,
    )
    expect(screen.queryByRole('link', { name: /Create task|Edit/ })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Delete/ })).not.toBeInTheDocument()
    expect(screen.queryByText('Assignee')).not.toBeInTheDocument()
    // Members never call the Admin-only users endpoint.
    expect(get).not.toHaveBeenCalledWith('/api/users', expect.anything())
  })

  it('filters the list from a status figure', async () => {
    mockApi()
    const { router } = renderMyTasks()

    fireEvent.click(await screen.findByRole('link', { name: 'View completed tasks' }))

    expect(router.state.location.search).toBe('?status=Completed')
    expect(screen.getByLabelText('Status')).toHaveValue('Completed')
  })

  it('updates the status of one of their tasks', async () => {
    mockApi()
    const patch = vi
      .spyOn(apiClient, 'patch')
      .mockResolvedValue(ok({ ...tasks[0], status: 'Completed' }))
    renderMyTasks()

    fireEvent.change(await screen.findByLabelText('Status of Write report'), {
      target: { value: 'Completed' },
    })

    expect(await screen.findByText('"Write report" is now Completed.')).toBeInTheDocument()
    expect(patch).toHaveBeenCalledWith(`/api/tasks/${tasks[0].id}/status`, { status: 'Completed' })
  })

  it('explains the empty list', async () => {
    mockApi([])
    renderMyTasks()

    expect(await screen.findByText('No tasks assigned to you')).toBeInTheDocument()
    expect(await screen.findByRole('group', { name: 'Assigned to me: 0' })).toBeInTheDocument()
  })
})
