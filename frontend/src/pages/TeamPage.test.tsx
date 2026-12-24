import { fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { assignableUsers, ok } from '../test/mockApi'
import { adminUser, makeTask, renderWithProviders } from '../test/renderWithProviders'
import type { PagedResult } from '../types/api'
import type { UserQuery, UserSummary } from '../types/user'
import { TeamPage } from './TeamPage'

const [uma, sam] = assignableUsers
const everyone: UserSummary[] = [adminUser, uma, sam]

function paged<T>(items: T[], pageSize = 20): PagedResult<T> {
  return { items, page: 1, pageSize, totalCount: items.length, totalPages: 1 }
}

function mockApi() {
  return vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
    if (url === '/api/users') {
      const { role } = config?.params as UserQuery
      return ok(paged(role ? everyone.filter((user) => user.role === role) : everyone))
    }
    if (url === '/api/tasks') {
      return ok(
        paged(
          [
            makeTask({ id: 'd0000000-0000-4000-8000-000000000001', dueDate: '2020-01-01' }),
            makeTask({ id: 'd0000000-0000-4000-8000-000000000002', status: 'Completed' }),
          ],
          100,
        ),
      )
    }
    throw new Error(`Unexpected GET ${url}`)
  })
}

function renderTeam(initialEntry = '/admin/team') {
  return renderWithProviders(<TeamPage />, { user: adminUser, path: '/admin/team', initialEntry })
}

describe('TeamPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('lists every account with its role and assigned tasks', async () => {
    const get = mockApi()
    renderTeam()

    const umaRow = (await screen.findByText(uma.email)).closest('tr')!
    expect(within(umaRow).getByText('User')).toBeInTheDocument()
    // One open (and overdue) task, one completed.
    await vi.waitFor(() =>
      expect(
        within(umaRow)
          .getAllByRole('cell')
          .map((cell) => cell.textContent),
      ).toEqual([expect.stringContaining(uma.name), 'User', '1', '1', '1', 'Assign task']),
    )
    expect(get).toHaveBeenCalledWith('/api/users', { params: { page: 1, pageSize: 20 } })
  })

  it('offers "Assign task" only for accounts that can be assigned tasks', async () => {
    mockApi()
    renderTeam()

    expect(
      await screen.findByRole('link', { name: `Assign a task to ${sam.name}` }),
    ).toHaveAttribute('href', `/admin/tasks/new?assignee=${sam.id}`)
    const adminRow = screen.getByText(adminUser.email).closest('tr')!
    expect(within(adminRow).getByText('Admin')).toBeInTheDocument()
    expect(within(adminRow).queryByRole('link')).not.toBeInTheDocument()
  })

  it('filters by role through the URL', async () => {
    const get = mockApi()
    const { router } = renderTeam()

    await screen.findByText(adminUser.email)
    fireEvent.change(screen.getByLabelText('Role'), { target: { value: 'Admin' } })

    expect(router.state.location.search).toBe('?role=Admin')
    await vi.waitFor(() =>
      expect(get).toHaveBeenCalledWith('/api/users', {
        params: { page: 1, pageSize: 20, role: 'Admin' },
      }),
    )
    await vi.waitFor(() => expect(screen.queryByText(uma.email)).not.toBeInTheDocument())
  })
})
