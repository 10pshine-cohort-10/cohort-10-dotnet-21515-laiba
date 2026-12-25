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

  it('says when the workload figures cover only part of the tasks', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url === '/api/users') return ok(paged(everyone))
      if (url === '/api/tasks') {
        const { page } = config?.params as { page: number }
        const task = makeTask({
          id: `d0000000-0000-4000-8000-0000000000${String(page).padStart(2, '0')}`,
        })
        return ok({ items: [task], page, pageSize: 100, totalCount: 1500, totalPages: 15 })
      }
      throw new Error(`Unexpected GET ${url}`)
    })
    renderTeam()

    expect(
      await screen.findByText(/These figures cover the first 10 of 1,500 tasks/),
    ).toBeInTheDocument()
  })

  it('does not show the notice when every task was loaded', async () => {
    mockApi()
    renderTeam()

    await screen.findByText(uma.email)
    await vi.waitFor(() =>
      expect(
        within(screen.getByText(uma.email).closest('tr')!).getByText('Assign task'),
      ).toBeInTheDocument(),
    )
    expect(screen.queryByText(/These figures cover/)).not.toBeInTheDocument()
  })

  it('goes to the last page, instead of saying there are no accounts, for a page past the end', async () => {
    const get = vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url === '/api/users') {
        const { page } = config?.params as UserQuery
        const items = page === 2 ? [sam] : []
        return ok({ items, page, pageSize: 20, totalCount: 21, totalPages: 2 })
      }
      if (url === '/api/tasks') return ok(paged([], 100))
      throw new Error(`Unexpected GET ${url}`)
    })
    const { router } = renderTeam('/admin/team?page=5')

    expect(await screen.findByText(sam.email)).toBeInTheDocument()
    expect(router.state.location.search).toBe('?page=2')
    expect(router.state.historyAction).toBe('REPLACE')
    expect(screen.queryByText('No accounts yet')).not.toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/api/users', { params: { page: 5, pageSize: 20 } })
  })

  it('never says there are no accounts while accounts exist on other pages', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url === '/api/users') {
        const { page } = config?.params as UserQuery
        // The page stays empty, e.g. while the move to the last page is under way.
        return ok({ items: [], page, pageSize: 20, totalCount: 21, totalPages: 2 })
      }
      if (url === '/api/tasks') return ok(paged([], 100))
      throw new Error(`Unexpected GET ${url}`)
    })
    renderTeam('/admin/team?page=5&role=User')

    expect(await screen.findByText('No members on this page')).toBeInTheDocument()
    expect(screen.queryByText('No accounts yet')).not.toBeInTheDocument()
    expect(screen.queryByText('No accounts with the User role')).not.toBeInTheDocument()
  })

  it('says no accounts have the role only when none do', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
      if (url === '/api/users') return ok(paged([]))
      if (url === '/api/tasks') return ok(paged([], 100))
      throw new Error(`Unexpected GET ${url}`)
    })
    renderTeam('/admin/team?role=Admin')

    expect(await screen.findByText('No accounts with the Admin role')).toBeInTheDocument()
  })
})
