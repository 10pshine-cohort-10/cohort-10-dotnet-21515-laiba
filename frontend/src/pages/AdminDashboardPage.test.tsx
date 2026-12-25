import { fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { assignableUsers, ok } from '../test/mockApi'
import { adminUser, makeTask, renderWithProviders } from '../test/renderWithProviders'
import type { PagedResult } from '../types/api'
import type { Task, TaskQuery } from '../types/task'
import type { UserQuery, UserSummary } from '../types/user'
import { AdminDashboardPage } from './AdminDashboardPage'

const [uma, sam] = assignableUsers

const tasks: Task[] = [
  makeTask({
    id: 'd0000000-0000-4000-8000-000000000001',
    title: 'Fix login bug',
    status: 'Pending',
    priority: 'High',
    dueDate: '2020-01-15',
    createdAtUtc: '2026-12-05T10:00:00Z',
  }),
  makeTask({
    id: 'd0000000-0000-4000-8000-000000000002',
    title: 'Write release notes',
    status: 'InProgress',
    priority: 'Medium',
    createdAtUtc: '2026-12-04T10:00:00Z',
  }),
  makeTask({
    id: 'd0000000-0000-4000-8000-000000000003',
    title: 'Archive old tickets',
    status: 'Completed',
    priority: 'Low',
    assignedToUserId: sam.id,
    assignedToName: sam.name,
    createdAtUtc: '2026-12-03T10:00:00Z',
  }),
  makeTask({
    id: 'd0000000-0000-4000-8000-000000000004',
    title: 'Plan offsite',
    status: 'Pending',
    priority: 'High',
    assignedToUserId: null,
    assignedToName: null,
    createdAtUtc: '2026-12-06T10:00:00Z',
  }),
]

function paged<T>(items: T[], overrides: Partial<PagedResult<T>> = {}): PagedResult<T> {
  return { items, page: 1, pageSize: 100, totalCount: items.length, totalPages: 1, ...overrides }
}

interface Responses {
  tasks?: (query: TaskQuery) => PagedResult<Task>
  users?: (query: UserQuery) => PagedResult<UserSummary>
  tasksError?: ApiError
}

function mockApi({ tasks: taskPages, users, tasksError }: Responses = {}) {
  return vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
    if (url === '/api/tasks') {
      if (tasksError) throw tasksError
      return ok(taskPages ? taskPages(config?.params as TaskQuery) : paged(tasks))
    }
    if (url === '/api/users') {
      return ok(
        users ? users(config?.params as UserQuery) : paged(assignableUsers, { totalCount: 12 }),
      )
    }
    throw new Error(`Unexpected GET ${url}`)
  })
}

/** `count` User accounts, "Member 1" to "Member <count>", served 100 per page as the API does. */
function manyMembers(count: number) {
  const members: UserSummary[] = Array.from({ length: count }, (_, index) => ({
    id: `e0000000-0000-4000-8000-${String(index + 1).padStart(12, '0')}`,
    name: `Member ${index + 1}`,
    email: `member${index + 1}@example.com`,
    role: 'User',
  }))
  const pages = ({ page, pageSize }: UserQuery) =>
    paged(members.slice((page - 1) * pageSize, page * pageSize), {
      page,
      pageSize,
      totalCount: count,
      totalPages: Math.ceil(count / pageSize),
    })
  return { members, pages }
}

function renderDashboard() {
  return renderWithProviders(<AdminDashboardPage />, {
    user: adminUser,
    path: '/admin/dashboard',
  })
}

const figure = (name: string) => screen.findByRole('group', { name })

describe('AdminDashboardPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('works out every headline figure from the tasks and users the API returns', async () => {
    mockApi()
    renderDashboard()

    expect(await figure('Total tasks: 4')).toBeInTheDocument()
    expect(await figure('Pending: 2')).toBeInTheDocument()
    expect(await figure('In progress: 1')).toBeInTheDocument()
    expect(await figure('Completed: 1')).toBeInTheDocument()
    expect(await figure('Overdue: 1')).toBeInTheDocument()
    // The users endpoint's total, not just the loaded page.
    expect(await figure('Team members: 12')).toBeInTheDocument()
  })

  it('reads every task (all pages) and only the User accounts', async () => {
    const get = mockApi({
      tasks: ({ page }) =>
        paged([makeTask({ id: `d0000000-0000-4000-8000-00000000000${page}` })], {
          page,
          totalCount: 3,
          totalPages: 3,
        }),
    })
    renderDashboard()

    expect(await figure('Total tasks: 3')).toBeInTheDocument()
    for (const page of [1, 2, 3]) {
      expect(get).toHaveBeenCalledWith('/api/tasks', { params: { page, pageSize: 100 } })
    }
    expect(get).toHaveBeenCalledWith('/api/users', {
      params: { role: 'User', page: 1, pageSize: 100 },
    })
  })

  it('links the status figures to the filtered task list', async () => {
    mockApi()
    renderDashboard()

    expect(await screen.findByRole('link', { name: 'View pending tasks' })).toHaveAttribute(
      'href',
      '/admin/tasks?status=Pending',
    )
  })

  it('shows the distributions with their figures as text', async () => {
    mockApi()
    renderDashboard()

    const byStatus = await screen.findByRole('list', { name: 'Tasks by status' })
    expect(within(byStatus).getByText('Pending').closest('li')).toHaveTextContent('2 · 50%')
    const byPriority = screen.getByRole('list', { name: 'Tasks by priority' })
    expect(within(byPriority).getByText('High').closest('li')).toHaveTextContent('2 · 50%')
    expect(within(byPriority).getByText('Low').closest('li')).toHaveTextContent('1 · 25%')
  })

  it('lists the newest tasks and assignments', async () => {
    mockApi()
    renderDashboard()

    const recent = await screen.findByRole('region', { name: 'Recent tasks' })
    const titles = within(within(recent).getByRole('table'))
      .getAllByRole('link')
      .map((link) => link.textContent)
    expect(titles).toEqual([
      'Plan offsite',
      'Fix login bug',
      'Write release notes',
      'Archive old tickets',
    ])
    expect(within(recent).getByRole('link', { name: 'Fix login bug' })).toHaveAttribute(
      'href',
      `/admin/tasks/${tasks[0].id}`,
    )
    // Only tasks with an assignee: the unassigned "Plan offsite" is left out.
    const assigned = screen.getByRole('region', { name: 'Recently assigned' })
    expect(
      within(assigned)
        .getAllByRole('link')
        .map((link) => link.textContent),
    ).toEqual(['Fix login bug', 'Write release notes', 'Archive old tickets'])
  })

  it("shows each member's workload, busiest first", async () => {
    mockApi()
    renderDashboard()

    const panel = await screen.findByRole('region', { name: 'Team workload' })
    const rows = within(await within(panel).findByRole('table'))
      .getAllByRole('row')
      .slice(1)
    expect(rows.map((row) => within(row).getByText(/User|Second/).textContent)).toEqual([
      uma.name,
      sam.name,
    ])
    // Uma: one Pending (overdue) and one In progress; Sam: one Completed.
    expect(
      within(rows[0])
        .getAllByRole('cell')
        .map((cell) => cell.textContent),
    ).toEqual([expect.stringContaining(uma.name), '2', '1', '1', '0', '0%'])
  })

  it('offers to create the first task when there are none', async () => {
    mockApi({ tasks: () => paged<Task>([], { totalPages: 0 }) })
    renderDashboard()

    expect(await screen.findByText('No tasks yet')).toBeInTheDocument()
    expect(await figure('Total tasks: 0')).toBeInTheDocument()
  })

  it('shows an error with a working retry', async () => {
    const get = mockApi({
      tasksError: new ApiError({ status: 500, message: 'Something went wrong.' }),
    })
    renderDashboard()

    expect(await screen.findByText('The overview could not be loaded')).toBeInTheDocument()
    get.mockRestore()
    mockApi()
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await figure('Total tasks: 4')).toBeInTheDocument()
  })

  it('ranks the workload of members beyond the first page of 100 accounts', async () => {
    const { members, pages } = manyMembers(150)
    const busiest = members[149]
    const get = mockApi({
      users: pages,
      tasks: () =>
        paged(
          [1, 2].map((n) =>
            makeTask({
              id: `d0000000-0000-4000-8000-00000000010${n}`,
              assignedToUserId: busiest.id,
              assignedToName: busiest.name,
            }),
          ),
        ),
    })
    renderDashboard()

    const panel = await screen.findByRole('region', { name: 'Team workload' })
    const rows = within(await within(panel).findByRole('table'))
      .getAllByRole('row')
      .slice(1)
    expect(within(rows[0]).getByText(busiest.name)).toBeInTheDocument()
    expect(within(panel).getByText('Tasks per team member, busiest first')).toBeInTheDocument()
    expect(await figure('Team members: 150')).toBeInTheDocument()
    expect(screen.queryByText(/could not be loaded/)).not.toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/api/users', {
      params: { role: 'User', page: 2, pageSize: 100 },
    })
  })

  it('reads at most 10 pages of members, and says when the ranking covers only part of them', async () => {
    const { pages } = manyMembers(1050)
    const get = mockApi({ users: pages })
    renderDashboard()

    const panel = await screen.findByRole('region', { name: 'Team workload' })
    expect(
      await within(panel).findByText(
        'Tasks per team member, busiest first, among the first 1,000 of 1,050 members',
      ),
    ).toBeInTheDocument()
    const userPages = get.mock.calls.filter(([url]) => url === '/api/users')
    expect(userPages).toHaveLength(10)
  })

  it('counts and ranks only the accounts that can be assigned tasks, never an Admin', async () => {
    const { members } = manyMembers(3)
    const everyone: UserSummary[] = [adminUser, ...members]
    const get = mockApi({
      // As the API does: role=User leaves out every Admin.
      users: ({ role }) =>
        paged(role === 'User' ? everyone.filter((user) => user.role === 'User') : everyone),
      tasks: () =>
        paged([
          makeTask({
            id: 'd0000000-0000-4000-8000-000000000201',
            assignedToUserId: adminUser.id,
            assignedToName: adminUser.name,
          }),
        ]),
    })
    renderDashboard()

    expect(await figure('Team members: 3')).toBeInTheDocument()
    const panel = screen.getByRole('region', { name: 'Team workload' })
    const table = await within(panel).findByRole('table')
    expect(within(table).queryByText(adminUser.name)).not.toBeInTheDocument()
    expect(within(table).getAllByRole('row').slice(1)).toHaveLength(3)
    for (const [url, config] of get.mock.calls) {
      if (url === '/api/users') {
        expect(config).toEqual({ params: expect.objectContaining({ role: 'User' }) })
      }
    }
  })

  it('counts and ranks the same loaded members, and says so, when a later page of members fails', async () => {
    const { members, pages } = manyMembers(150)
    const onPageTwo = members[120]
    mockApi({
      users: (query) => {
        if (query.page === 2) {
          throw new ApiError({ status: 500, message: 'Something went wrong on our side.' })
        }
        return pages(query)
      },
      tasks: () =>
        paged([
          makeTask({
            id: 'd0000000-0000-4000-8000-000000000301',
            assignedToUserId: onPageTwo.id,
            assignedToName: onPageTwo.name,
          }),
        ]),
    })
    renderDashboard()

    // The count is the 100 members that loaded, not the 150 the API reported: the same ones ranked below.
    expect(await figure('Team members: 100')).toBeInTheDocument()
    expect(screen.getByText('Loaded so far; 50 could not be loaded')).toBeInTheDocument()
    const panel = screen.getByRole('region', { name: 'Team workload' })
    expect(
      within(panel).getByText(
        'Tasks per team member, busiest first, among the 100 members that loaded',
      ),
    ).toBeInTheDocument()
    expect(within(panel).getByRole('status')).toHaveTextContent(
      'Some team members could not be loaded',
    )
    expect(within(panel).queryByText(onPageTwo.name)).not.toBeInTheDocument()
    expect(within(await within(panel).findByRole('table')).getAllByRole('row')).toHaveLength(7)
  })

  it('says when the figures cover only part of the tasks', async () => {
    mockApi({
      tasks: ({ page }) =>
        paged(
          [makeTask({ id: `d0000000-0000-4000-8000-0000000000${String(page).padStart(2, '0')}` })],
          {
            page,
            totalCount: 1500,
            totalPages: 15,
          },
        ),
    })
    renderDashboard()

    expect(
      await screen.findByText(/These figures cover the first 10 of 1,500 tasks/),
    ).toBeInTheDocument()
  })
})
