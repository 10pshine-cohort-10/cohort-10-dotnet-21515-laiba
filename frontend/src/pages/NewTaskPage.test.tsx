import { fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { assignableUsers, categories, mockGet, ok } from '../test/mockApi'
import { makeTask, renderWithProviders } from '../test/renderWithProviders'
import type { PagedResult } from '../types/api'
import type { UserQuery, UserSummary } from '../types/user'
import { NewTaskPage } from './NewTaskPage'

function renderNewTaskPage(initialEntry = '/admin/tasks/new') {
  return renderWithProviders(<NewTaskPage />, {
    path: '/admin/tasks/new',
    initialEntry,
    routes: [{ path: '/admin/tasks/:id', element: <p>Task detail page</p> }],
  })
}

/**
 * Answers GET /api/categories, and GET /api/users with `count` User accounts ("Member 1" to "Member <count>"),
 * 100 per page as the API serves them; `failingPage` fails with a server error.
 */
function mockMembers(count: number, failingPage?: number) {
  const members: UserSummary[] = Array.from({ length: count }, (_, index) => ({
    id: `e0000000-0000-4000-8000-${String(index + 1).padStart(12, '0')}`,
    name: `Member ${index + 1}`,
    email: `member${index + 1}@example.com`,
    role: 'User',
  }))
  const get = vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
    if (url === '/api/categories') return ok(categories)
    if (url === '/api/users') {
      const { page, pageSize } = config?.params as UserQuery
      if (page === failingPage) {
        throw new ApiError({ status: 500, message: 'Something went wrong on our side.' })
      }
      const result: PagedResult<UserSummary> = {
        items: members.slice((page - 1) * pageSize, page * pageSize),
        page,
        pageSize,
        totalCount: count,
        totalPages: Math.ceil(count / pageSize),
      }
      return ok(result)
    }
    throw new Error(`Unexpected GET ${url}`)
  })
  const userRequests = () => get.mock.calls.filter(([url]) => url === '/api/users').length
  return { members, userRequests }
}

const decisionNeeded = 'Choose an assignee, or confirm that the task should be created unassigned.'

function fillRequired() {
  fill('Title', 'Plan sprint')
  fill('Category', categories[0].id)
}

function fill(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label, { exact: false }), { target: { value } })
}

describe('NewTaskPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('offers the categories and only User accounts as assignees', async () => {
    const get = mockGet()
    renderNewTaskPage()

    const assignee = await screen.findByLabelText('Assignee')
    expect(
      within(assignee)
        .getAllByRole('option')
        .map((option) => option.textContent),
    ).toEqual(['Unassigned', ...assignableUsers.map((user) => `${user.name} (${user.email})`)])
    const category = screen.getByLabelText('Category', { exact: false })
    expect(
      within(category)
        .getAllByRole('option')
        .map((option) => option.textContent),
    ).toEqual(['Select a category', ...categories.map((item) => item.name)])
    expect(get).toHaveBeenCalledWith('/api/users', {
      params: { role: 'User', page: 1, pageSize: 100 },
    })
  })

  it('validates before sending anything', async () => {
    mockGet()
    const post = vi.spyOn(apiClient, 'post')
    renderNewTaskPage()

    fireEvent.click(await screen.findByRole('button', { name: 'Create task' }))

    expect(await screen.findByText('Title is required.')).toBeInTheDocument()
    expect(screen.getByText('Category is required.')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()
  })

  it('creates the task and opens it', async () => {
    mockGet()
    const created = makeTask({ title: 'Plan sprint' })
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(created))
    const { router } = renderNewTaskPage()

    await screen.findByLabelText('Assignee')
    fill('Title', '  Plan sprint ')
    fill('Description', 'Agree on the goals')
    fill('Priority', 'High')
    fill('Category', categories[1].id)
    fill('Assignee', assignableUsers[1].id)
    fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

    expect(await screen.findByText('Task detail page')).toBeInTheDocument()
    expect(post).toHaveBeenCalledWith('/api/tasks', {
      title: 'Plan sprint',
      description: 'Agree on the goals',
      priority: 'High',
      dueDate: null,
      categoryId: categories[1].id,
      assignedToUserId: assignableUsers[1].id,
    })
    expect(router.state.location.pathname).toBe(`/admin/tasks/${created.id}`)
  })

  it('offers and assigns members beyond the first page of 100 accounts', async () => {
    const members: UserSummary[] = Array.from({ length: 150 }, (_, index) => ({
      id: `e0000000-0000-4000-8000-${String(index + 1).padStart(12, '0')}`,
      name: `Member ${index + 1}`,
      email: `member${index + 1}@example.com`,
      role: 'User',
    }))
    vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url === '/api/categories') return ok(categories)
      if (url === '/api/users') {
        const { page, pageSize } = config?.params as UserQuery
        const result: PagedResult<UserSummary> = {
          items: members.slice((page - 1) * pageSize, page * pageSize),
          page,
          pageSize,
          totalCount: members.length,
          totalPages: Math.ceil(members.length / pageSize),
        }
        return ok(result)
      }
      throw new Error(`Unexpected GET ${url}`)
    })
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
    renderNewTaskPage()
    const last = members[149]

    const assignee = await screen.findByLabelText('Assignee')
    expect(within(assignee).getAllByRole('option')).toHaveLength(151)
    expect(
      within(assignee).getByRole('option', { name: `${last.name} (${last.email})` }),
    ).toBeInTheDocument()
    expect(screen.queryByText(/Showing the first/)).not.toBeInTheDocument()
    expect(screen.queryByText(/could not be loaded/)).not.toBeInTheDocument()
    fill('Title', 'Plan sprint')
    fill('Category', categories[0].id)
    fill('Assignee', last.id)
    fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

    await vi.waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        '/api/tasks',
        expect.objectContaining({ assignedToUserId: last.id }),
      ),
    )
  })

  it('keeps the users that loaded, and says some may be missing, when a later page fails', async () => {
    const members: UserSummary[] = Array.from({ length: 150 }, (_, index) => ({
      id: `e0000000-0000-4000-8000-${String(index + 1).padStart(12, '0')}`,
      name: `Member ${index + 1}`,
      email: `member${index + 1}@example.com`,
      role: 'User',
    }))
    const get = vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url === '/api/categories') return ok(categories)
      if (url === '/api/users') {
        const { page, pageSize } = config?.params as UserQuery
        if (page === 2) {
          throw new ApiError({ status: 500, message: 'Something went wrong on our side.' })
        }
        return ok({
          items: members.slice(0, pageSize),
          page,
          pageSize,
          totalCount: members.length,
          totalPages: 2,
        })
      }
      throw new Error(`Unexpected GET ${url}`)
    })
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
    renderNewTaskPage()

    const assignee = await screen.findByLabelText('Assignee')
    expect(assignee).toBeEnabled()
    expect(within(assignee).getAllByRole('option')).toHaveLength(101)
    expect(
      screen.getByText(
        'Some users could not be loaded, so only 100 of 150 are listed and some accounts may be missing.',
      ),
    ).toBeInTheDocument()
    fill('Title', 'Plan sprint')
    fill('Category', categories[0].id)
    fill('Assignee', members[99].id)
    fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

    await vi.waitFor(() =>
      expect(post).toHaveBeenCalledWith(
        '/api/tasks',
        expect.objectContaining({ assignedToUserId: members[99].id }),
      ),
    )
    // Each page is read once: the failed page is not requested again.
    expect(get.mock.calls.filter(([url]) => url === '/api/users')).toHaveLength(2)
    // Nobody was handed over, so there is no decision to ask for: only the general warning.
    expect(screen.queryByRole('button', { name: 'Create unassigned' })).not.toBeInTheDocument()
  })

  it('shows server validation errors beside their fields', async () => {
    mockGet()
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: {
          assignedToUserId: ['Tasks can only be assigned to an existing user with the User role.'],
        },
      }),
    )
    renderNewTaskPage()

    await screen.findByLabelText('Assignee')
    fill('Title', 'Plan sprint')
    fill('Category', categories[0].id)
    fill('Assignee', assignableUsers[0].id)
    fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

    expect(
      await screen.findByText('Tasks can only be assigned to an existing user with the User role.'),
    ).toHaveAttribute('id', 'task-assignee-error')
    expect(screen.getByLabelText('Assignee')).toHaveFocus()
  })

  it('shows a form-level message for errors without a field', async () => {
    mockGet()
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({ status: 403, message: 'Only an Admin can perform this action.' }),
    )
    renderNewTaskPage()

    await screen.findByLabelText('Assignee')
    fill('Title', 'Plan sprint')
    fill('Category', categories[0].id)
    fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Only an Admin can perform this action.',
    )
  })

  it('preselects the member chosen with "Assign task"', async () => {
    mockGet()
    renderNewTaskPage(`/admin/tasks/new?assignee=${assignableUsers[1].id}`)

    expect(await screen.findByLabelText('Assignee')).toHaveValue(assignableUsers[1].id)
  })

  it('ignores a preselected assignee who cannot be assigned', async () => {
    mockGet()
    renderNewTaskPage('/admin/tasks/new?assignee=a0000000-0000-4000-8000-000000000099')

    expect(await screen.findByLabelText('Assignee')).toHaveValue('')
  })

  describe('a member handed over by "Assign task"', () => {
    it('is assigned without asking when on the first page', async () => {
      const { members } = mockMembers(150)
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage(`/admin/tasks/new?assignee=${members[4].id}`)

      expect(await screen.findByLabelText('Assignee')).toHaveValue(members[4].id)
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

      await vi.waitFor(() =>
        expect(post).toHaveBeenCalledWith(
          '/api/tasks',
          expect.objectContaining({ assignedToUserId: members[4].id }),
        ),
      )
    })

    it('is assigned without asking when on a later page that loaded', async () => {
      const { members, userRequests } = mockMembers(150)
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage(`/admin/tasks/new?assignee=${members[149].id}`)

      expect(await screen.findByLabelText('Assignee')).toHaveValue(members[149].id)
      expect(screen.queryByRole('button', { name: 'Create unassigned' })).not.toBeInTheDocument()
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

      await vi.waitFor(() =>
        expect(post).toHaveBeenCalledWith(
          '/api/tasks',
          expect.objectContaining({ assignedToUserId: members[149].id }),
        ),
      )
      expect(userRequests()).toBe(2)
    })

    it('is not dropped silently when beyond the 10-page limit: saving waits for a decision', async () => {
      const { members, userRequests } = mockMembers(1050)
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage(`/admin/tasks/new?assignee=${members[1049].id}`)

      expect(await screen.findByLabelText('Assignee')).toHaveValue('')
      expect(
        screen.getByText(
          'The team member chosen for this task could not be found among the users that loaded, so they cannot be verified. The task is currently unassigned: choose an assignee, or confirm that it should be created unassigned.',
        ),
      ).toBeInTheDocument()
      // The general hint about the limit stays beside the select.
      expect(screen.getByText('Showing the first 1000 of 1050 users.')).toBeInTheDocument()
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

      expect(await screen.findByText(decisionNeeded)).toBeInTheDocument()
      expect(screen.getByLabelText('Assignee')).toHaveFocus()
      expect(post).not.toHaveBeenCalled()
      expect(userRequests()).toBe(10)
    })

    it('is not dropped silently when on a page that failed: saving waits for a decision', async () => {
      const { members, userRequests } = mockMembers(150, 2)
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage(`/admin/tasks/new?assignee=${members[119].id}`)

      expect(await screen.findByLabelText('Assignee')).toHaveValue('')
      expect(
        screen.getByText(
          /could not be found among the users that loaded, so they cannot be verified/,
        ),
      ).toBeInTheDocument()
      expect(
        screen.getByText(
          'Some users could not be loaded, so only 100 of 150 are listed and some accounts may be missing.',
        ),
      ).toBeInTheDocument()
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

      expect(await screen.findByText(decisionNeeded)).toBeInTheDocument()
      expect(post).not.toHaveBeenCalled()
      expect(userRequests()).toBe(2)
    })

    it('is not dropped silently when no users could be loaded', async () => {
      const { members } = mockMembers(150, 1)
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage(`/admin/tasks/new?assignee=${members[0].id}`)

      expect(
        await screen.findByText(/The team member chosen for this task could not be loaded/),
      ).toBeInTheDocument()
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

      expect(await screen.findByText(decisionNeeded)).toBeInTheDocument()
      expect(post).not.toHaveBeenCalled()
    })

    it('says so, and still asks, when every user loaded and the account is not one of them', async () => {
      mockGet()
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage('/admin/tasks/new?assignee=a0000000-0000-4000-8000-000000000099')

      expect(
        await screen.findByText(
          /The team member chosen for this task is not an account that can be assigned tasks/,
        ),
      ).toBeInTheDocument()
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))

      expect(await screen.findByText(decisionNeeded)).toBeInTheDocument()
      expect(post).not.toHaveBeenCalled()
    })

    it('can be replaced by choosing another member', async () => {
      const { members } = mockMembers(150, 2)
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage(`/admin/tasks/new?assignee=${members[119].id}`)

      await screen.findByLabelText('Assignee')
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))
      await screen.findByText(decisionNeeded)
      fill('Assignee', members[7].id)

      expect(screen.queryByText(decisionNeeded)).not.toBeInTheDocument()
      expect(screen.queryByRole('button', { name: 'Create unassigned' })).not.toBeInTheDocument()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))
      await vi.waitFor(() =>
        expect(post).toHaveBeenCalledWith(
          '/api/tasks',
          expect.objectContaining({ assignedToUserId: members[7].id }),
        ),
      )
    })

    it('is left unassigned only once the admin confirms it', async () => {
      const { members } = mockMembers(150, 2)
      const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(makeTask()))
      renderNewTaskPage(`/admin/tasks/new?assignee=${members[119].id}`)

      await screen.findByLabelText('Assignee')
      fillRequired()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))
      await screen.findByText(decisionNeeded)
      fireEvent.click(screen.getByRole('button', { name: 'Create unassigned' }))

      expect(screen.queryByText(decisionNeeded)).not.toBeInTheDocument()
      expect(screen.queryByText(/The team member chosen/)).not.toBeInTheDocument()
      fireEvent.click(screen.getByRole('button', { name: 'Create task' }))
      await vi.waitFor(() =>
        expect(post).toHaveBeenCalledWith(
          '/api/tasks',
          expect.objectContaining({ assignedToUserId: null }),
        ),
      )
      expect(post).toHaveBeenCalledTimes(1)
    })
  })
})
