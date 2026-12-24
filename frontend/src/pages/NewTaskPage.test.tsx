import { fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { assignableUsers, categories, mockGet, ok } from '../test/mockApi'
import { makeTask, renderWithProviders } from '../test/renderWithProviders'
import { NewTaskPage } from './NewTaskPage'

function renderNewTaskPage(initialEntry = '/admin/tasks/new') {
  return renderWithProviders(<NewTaskPage />, {
    path: '/admin/tasks/new',
    initialEntry,
    routes: [{ path: '/admin/tasks/:id', element: <p>Task detail page</p> }],
  })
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
})
