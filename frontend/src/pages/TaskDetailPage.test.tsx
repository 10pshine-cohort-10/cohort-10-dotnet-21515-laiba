import { fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { mockGet, ok } from '../test/mockApi'
import { adminUser, makeTask, normalUser, renderWithProviders } from '../test/renderWithProviders'
import { EditTaskPage } from './EditTaskPage'
import { TaskDetailPage } from './TaskDetailPage'

const task = makeTask({ description: 'Line one\nLine two' })
const taskUrl = `/api/tasks/${task.id}`

function renderDetail(user = adminUser) {
  return renderWithProviders(<TaskDetailPage />, {
    user,
    path: '/admin/tasks/:id',
    initialEntry: {
      pathname: `/admin/tasks/${task.id}`,
      state: { from: '/admin/tasks?status=Pending' },
    },
    routes: [
      { path: '/admin/tasks', element: <p>Task list page</p> },
      { path: '/admin/tasks/:id/edit', element: <EditTaskPage /> },
    ],
  })
}

describe('TaskDetailPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('shows every field of the task', async () => {
    mockGet({ [taskUrl]: () => task })
    renderDetail()

    expect(await screen.findByRole('heading', { name: 'Write report' })).toBeInTheDocument()
    expect(screen.getByText(/Line one/)).toHaveTextContent('Line one Line two')
    expect(screen.getByText('Work')).toBeInTheDocument()
    expect(screen.getByText('Uma User')).toBeInTheDocument()
    expect(screen.getByLabelText('Status of Write report')).toHaveValue('Pending')
    expect(screen.getByRole('link', { name: 'Back to all tasks' })).toHaveAttribute(
      'href',
      '/admin/tasks?status=Pending',
    )
  })

  it('hides the Admin actions from a User', async () => {
    mockGet({ [taskUrl]: () => task })
    renderDetail(normalUser)

    await screen.findByRole('heading', { name: 'Write report' })
    expect(screen.queryByRole('link', { name: 'Edit' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Delete' })).not.toBeInTheDocument()
  })

  it('sends a User back to their own task list, not the Admin one', async () => {
    mockGet({ [taskUrl]: () => task })
    renderWithProviders(<TaskDetailPage />, {
      user: normalUser,
      path: '/my-tasks/:id',
      initialEntry: `/my-tasks/${task.id}`,
    })

    expect(await screen.findByRole('link', { name: 'Back to my tasks' })).toHaveAttribute(
      'href',
      '/my-tasks',
    )
  })

  it('explains a 404 without revealing whether the task exists', async () => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(
      new ApiError({ status: 404, message: 'Not found' }),
    )
    renderDetail(normalUser)

    expect(await screen.findByText('Task not found')).toBeInTheDocument()
    expect(
      screen.getByText('It may have been deleted, or it is not assigned to you.'),
    ).toBeInTheDocument()
  })

  it('deletes after confirmation and returns to the filtered list', async () => {
    mockGet({ [taskUrl]: () => task })
    const remove = vi.spyOn(apiClient, 'delete').mockResolvedValue(ok(undefined))
    const { router } = renderDetail()

    fireEvent.click(await screen.findByRole('button', { name: 'Delete' }))
    fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Delete task' }))

    expect(await screen.findByText('Task list page')).toBeInTheDocument()
    expect(remove).toHaveBeenCalledWith(taskUrl)
    expect(router.state.location.search).toBe('?status=Pending')
  })

  it('edits the task through the edit page', async () => {
    mockGet({ [taskUrl]: () => task })
    const put = vi
      .spyOn(apiClient, 'put')
      .mockResolvedValue(ok({ ...task, title: 'Write final report' }))
    const { router } = renderDetail()

    fireEvent.click(await screen.findByRole('link', { name: 'Edit' }))
    const title = await screen.findByLabelText('Title', { exact: false })
    expect(title).toHaveValue('Write report')
    expect(screen.getByLabelText('Assignee')).toHaveValue(normalUser.id)
    fireEvent.change(title, { target: { value: 'Write final report' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save changes' }))

    expect(await screen.findByText('"Write final report" was saved.')).toBeInTheDocument()
    expect(put).toHaveBeenCalledWith(taskUrl, {
      title: 'Write final report',
      description: 'Line one\nLine two',
      priority: 'High',
      dueDate: task.dueDate,
      categoryId: task.categoryId,
      assignedToUserId: normalUser.id,
    })
    expect(router.state.location.pathname).toBe(`/admin/tasks/${task.id}`)
  })
})
