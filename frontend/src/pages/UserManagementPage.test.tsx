import { act, fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { assignableUsers, ok } from '../test/mockApi'
import { adminUser, renderWithProviders } from '../test/renderWithProviders'
import type { PagedResult } from '../types/api'
import type { UserQuery, UserSummary } from '../types/user'
import { SEARCH_DELAY_MS } from '../features/users/UserFilters'
import { UserManagementPage } from './UserManagementPage'

const [uma, sam] = assignableUsers
const otherAdmin: UserSummary = {
  id: 'a0000000-0000-4000-8000-000000000009',
  name: 'Otto Admin',
  email: 'otto@example.com',
  role: 'Admin',
}
const everyone: UserSummary[] = [adminUser, otherAdmin, uma, sam]

function paged(items: UserSummary[]): PagedResult<UserSummary> {
  return { items, page: 1, pageSize: 20, totalCount: items.length, totalPages: 1 }
}

function mockUsers(users: UserSummary[] = everyone) {
  return vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
    if (url !== '/api/users') {
      throw new Error(`Unexpected GET ${url}`)
    }
    const { role, search } = config?.params as UserQuery
    return ok(
      paged(
        users.filter(
          (user) =>
            (!role || user.role === role) &&
            (!search || `${user.name} ${user.email}`.toLowerCase().includes(search.toLowerCase())),
        ),
      ),
    )
  })
}

function renderPage(options: Parameters<typeof renderWithProviders>[1] = {}) {
  return renderWithProviders(<UserManagementPage />, {
    user: adminUser,
    path: '/admin/users',
    ...options,
  })
}

async function rowOf(user: UserSummary) {
  return (await screen.findByText(user.email)).closest('tr')!
}

describe('UserManagementPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('lists every account with its role, marking the signed-in Admin', async () => {
    const get = mockUsers()
    renderPage()

    const umaRow = await rowOf(uma)
    expect(within(umaRow).getByText('User')).toBeInTheDocument()
    expect(
      within(umaRow).getByRole('button', { name: `Make ${uma.name} an Admin` }),
    ).toBeInTheDocument()
    const ownRow = await rowOf(adminUser)
    expect(within(ownRow).getByText('You')).toBeInTheDocument()
    expect(
      within(ownRow).getByRole('button', { name: `Make ${adminUser.name} a User` }),
    ).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/api/users', { params: { page: 1, pageSize: 20 } })
  })

  it('filters by role through the URL', async () => {
    const get = mockUsers()
    const { router } = renderPage()
    await rowOf(uma)

    fireEvent.change(screen.getByLabelText('Role'), { target: { value: 'Admin' } })

    expect(await screen.findByText(otherAdmin.email)).toBeInTheDocument()
    await vi.waitFor(() => expect(screen.queryByText(uma.email)).not.toBeInTheDocument())
    expect(router.state.location.search).toBe('?role=Admin')
    expect(get).toHaveBeenLastCalledWith('/api/users', {
      params: { page: 1, pageSize: 20, role: 'Admin' },
    })
  })

  it('searches by name or email once typing pauses', async () => {
    const get = mockUsers()
    const { router } = renderPage()
    await rowOf(uma)

    fireEvent.change(screen.getByLabelText('Search'), { target: { value: ' sam ' } })
    expect(router.state.location.search).toBe('')

    await vi.waitFor(() => expect(router.state.location.search).toBe('?search=sam'), {
      timeout: SEARCH_DELAY_MS * 5,
    })
    await vi.waitFor(() =>
      expect(get).toHaveBeenLastCalledWith('/api/users', {
        params: { page: 1, pageSize: 20, search: 'sam' },
      }),
    )
    await vi.waitFor(() => expect(screen.queryByText(uma.email)).not.toBeInTheDocument())
    expect(screen.getByText(sam.email)).toBeInTheDocument()
  })

  it('drops a search still waiting to be sent when back or forward changes only the role', async () => {
    mockUsers()
    const { router } = renderPage()
    await rowOf(uma)
    fireEvent.change(screen.getByLabelText('Role'), { target: { value: 'User' } })
    await vi.waitFor(() => expect(router.state.location.search).toBe('?role=User'))

    fireEvent.change(screen.getByLabelText('Search'), { target: { value: 'sam' } })
    await act(() => router.navigate(-1))

    expect(router.state.location.search).toBe('')
    expect(screen.getByLabelText('Search')).toHaveValue('')
    await new Promise((resolve) => setTimeout(resolve, SEARCH_DELAY_MS * 2))
    expect(router.state.location.search).toBe('')
    expect(screen.getByLabelText('Role')).toHaveValue('')
  })

  it('drops a search still waiting to be sent when back or forward changes the search', async () => {
    mockUsers()
    const { router } = renderPage({ initialEntry: '/admin/users?search=uma' })
    await rowOf(uma)
    await act(() => router.navigate('/admin/users?search=otto'))
    await rowOf(otherAdmin)

    fireEvent.change(screen.getByLabelText('Search'), { target: { value: 'sam' } })
    await act(() => router.navigate(-1))

    expect(screen.getByLabelText('Search')).toHaveValue('uma')
    await new Promise((resolve) => setTimeout(resolve, SEARCH_DELAY_MS * 2))
    expect(router.state.location.search).toBe('?search=uma')
  })

  it('sends a waiting search with a role chosen meanwhile', async () => {
    mockUsers()
    const { router } = renderPage()
    await rowOf(uma)

    fireEvent.change(screen.getByLabelText('Search'), { target: { value: 'sam' } })
    fireEvent.change(screen.getByLabelText('Role'), { target: { value: 'User' } })
    expect(router.state.location.search).toBe('?role=User')

    await vi.waitFor(() => expect(router.state.location.search).toBe('?search=sam&role=User'), {
      timeout: SEARCH_DELAY_MS * 5,
    })
  })

  it('shows an empty state when nothing matches the filters', async () => {
    mockUsers()
    renderPage({ initialEntry: '/admin/users?search=nobody' })

    expect(await screen.findByText('No users match these filters')).toBeInTheDocument()
  })

  it('goes to the last page, instead of saying there are no accounts, for a page past the end', async () => {
    const get = vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url !== '/api/users') throw new Error(`Unexpected GET ${url}`)
      const { page } = config?.params as UserQuery
      return ok({
        items: page === 2 ? [sam] : [],
        page,
        pageSize: 20,
        totalCount: 21,
        totalPages: 2,
      })
    })
    const { router } = renderPage({ initialEntry: '/admin/users?page=5&role=User' })

    expect(await screen.findByText(sam.email)).toBeInTheDocument()
    expect(router.state.location.search).toBe('?role=User&page=2')
    expect(router.state.historyAction).toBe('REPLACE')
    expect(screen.queryByText('No accounts yet')).not.toBeInTheDocument()
    expect(get).toHaveBeenCalledWith('/api/users', {
      params: expect.objectContaining({ page: 5, role: 'User' }),
    })
  })

  it('never says there are no accounts while accounts exist on other pages', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url, config) => {
      if (url !== '/api/users') throw new Error(`Unexpected GET ${url}`)
      const { page } = config?.params as UserQuery
      // The page stays empty, e.g. while the move to the last page is under way.
      return ok({ items: [], page, pageSize: 20, totalCount: 21, totalPages: 2 })
    })
    renderPage({ initialEntry: '/admin/users?page=5' })

    expect(await screen.findByText('No users on this page')).toBeInTheDocument()
    expect(screen.queryByText('No accounts yet')).not.toBeInTheDocument()
  })

  it('shows an error state with a retry', async () => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(
      new ApiError({ status: 500, message: 'Server error.' }),
    )
    renderPage()

    expect(await screen.findByText('Users could not be loaded')).toBeInTheDocument()
    expect(screen.getByText('Server error.')).toBeInTheDocument()
  })

  it('promotes a User only after confirmation', async () => {
    mockUsers()
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue(ok({ ...uma, role: 'Admin' }))
    renderPage()

    fireEvent.click(
      within(await rowOf(uma)).getByRole('button', { name: `Make ${uma.name} an Admin` }),
    )
    const dialog = await screen.findByRole('dialog', { name: `Make ${uma.name} an Admin?` })
    expect(within(dialog).getByText(/signed out and the new role applies/)).toBeInTheDocument()
    expect(put).not.toHaveBeenCalled()

    fireEvent.click(within(dialog).getByRole('button', { name: 'Make Admin' }))

    expect(await screen.findByText(`${uma.name} is now an Admin.`)).toBeInTheDocument()
    expect(put).toHaveBeenCalledWith(`/api/users/${uma.id}/role`, { role: 'Admin' })
    await vi.waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('sends nothing when the confirmation is cancelled', async () => {
    mockUsers()
    const put = vi.spyOn(apiClient, 'put')
    renderPage()

    fireEvent.click(
      within(await rowOf(otherAdmin)).getByRole('button', {
        name: `Make ${otherAdmin.name} a User`,
      }),
    )
    fireEvent.click(
      within(await screen.findByRole('dialog')).getByRole('button', { name: 'Cancel' }),
    )

    await vi.waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(put).not.toHaveBeenCalled()
  })

  it("shows the backend's refusal to demote the last Admin inside the dialog", async () => {
    mockUsers([adminUser, uma])
    vi.spyOn(apiClient, 'put').mockRejectedValue(
      new ApiError({
        status: 409,
        message:
          'This is the only Admin account. Promote another user to Admin before changing this role.',
      }),
    )
    const logout = vi.fn()
    renderPage({ auth: { logout } })

    fireEvent.click(
      within(await rowOf(adminUser)).getByRole('button', { name: `Make ${adminUser.name} a User` }),
    )
    const dialog = await screen.findByRole('dialog')
    expect(within(dialog).getByText(/You are changing your own role/)).toBeInTheDocument()
    fireEvent.click(within(dialog).getByRole('button', { name: 'Make User' }))

    expect(await within(dialog).findByText(/This is the only Admin account/)).toBeInTheDocument()
    expect(logout).not.toHaveBeenCalled()
  })

  it('signs the Admin out after they demote themselves', async () => {
    mockUsers()
    vi.spyOn(apiClient, 'put').mockResolvedValue(ok({ ...adminUser, role: 'User' }))
    const logout = vi.fn()
    renderPage({ auth: { logout } })

    fireEvent.click(
      within(await rowOf(adminUser)).getByRole('button', { name: `Make ${adminUser.name} a User` }),
    )
    fireEvent.click(
      within(await screen.findByRole('dialog')).getByRole('button', { name: 'Make User' }),
    )

    await vi.waitFor(() => expect(logout).toHaveBeenCalledTimes(1))
  })
})
