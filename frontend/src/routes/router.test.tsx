import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router-dom'
import { apiClient } from '../api/client'
import { ToastProvider } from '../components/ui/Toast'
import { AuthContext } from '../hooks/authContext'
import { assignableUsers, categories, ok } from '../test/mockApi'
import { adminUser, authFor, normalUser } from '../test/renderWithProviders'
import type { User } from '../types/user'
import { routes } from './router'

// The first import of a lazy page compiles its modules (the overview pulls in the charting library), which
// can take several seconds under a parallel run.
const LAZY_LOAD = { timeout: 15_000 }
vi.setConfig({ testTimeout: 20_000 })

const emptyPage = { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 }

function renderApp(user: User | null, path: string) {
  vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
    if (url === '/api/categories') return ok(categories)
    if (url === '/api/tasks') return ok(emptyPage)
    if (url === '/api/users') {
      return ok({ items: assignableUsers, page: 1, pageSize: 100, totalCount: 2, totalPages: 1 })
    }
    throw new Error(`Unexpected GET ${url}`)
  })
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  render(
    <QueryClientProvider
      client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
    >
      <AuthContext.Provider value={authFor(user)}>
        <ToastProvider>
          <RouterProvider router={router} />
        </ToastProvider>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
  return router
}

describe('router', () => {
  afterEach(() => vi.restoreAllMocks())

  it('offers a signed-out visitor the forgot-password page from sign in', async () => {
    renderApp(null, '/login')

    expect(
      await screen.findByRole('link', { name: 'Forgot your password?' }, LAZY_LOAD),
    ).toHaveAttribute('href', '/forgot-password')
  })

  it.each([null, normalUser])('opens an emailed reset link for %s', async (user) => {
    renderApp(user, '/reset-password#userId=x&token=y')

    expect(
      await screen.findByRole('heading', { name: 'Choose a new password' }, LAZY_LOAD),
    ).toBeInTheDocument()
  })

  it('opens User management for an Admin', async () => {
    renderApp(adminUser, '/admin/users')

    expect(
      await screen.findByRole('heading', { name: 'User management' }, LAZY_LOAD),
    ).toBeInTheDocument()
  })

  it('loads a lazy page inside its layout', async () => {
    renderApp(null, '/login')

    expect(await screen.findByRole('heading', { name: 'Sign in' }, LAZY_LOAD)).toBeInTheDocument()
  })

  it('opens the Admin overview for an Admin at /', async () => {
    const router = renderApp(adminUser, '/')

    expect(await screen.findByRole('heading', { name: 'Overview' }, LAZY_LOAD)).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/admin/dashboard')
    expect(screen.getByRole('link', { name: 'Team members' })).toBeInTheDocument()
  })

  it('opens My tasks for a User at /', async () => {
    const router = renderApp(normalUser, '/')

    expect(
      await screen.findByRole('heading', { name: 'Welcome back, Uma' }, LAZY_LOAD),
    ).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/my-tasks')
    expect(screen.queryByRole('link', { name: 'Team members' })).not.toBeInTheDocument()
  })

  it.each([
    '/admin/dashboard',
    '/admin/tasks',
    '/admin/tasks/new',
    '/admin/team',
    '/admin/users',
    '/admin/categories',
  ])('keeps a User out of %s', async (path) => {
    renderApp(normalUser, path)

    expect(
      await screen.findByText("You don't have access to this page", {}, LAZY_LOAD),
    ).toBeInTheDocument()
    // Nothing of the Admin portal renders, and none of its data is requested.
    expect(screen.queryByRole('navigation', { name: 'Main' })).not.toBeInTheDocument()
    expect(apiClient.get).not.toHaveBeenCalled()
  })

  it('sends an Admin who opens the member portal to the Admin overview', async () => {
    const router = renderApp(adminUser, '/my-tasks')

    expect(await screen.findByRole('heading', { name: 'Overview' }, LAZY_LOAD)).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/admin/dashboard')
  })

  it('shows the not-found page for an unknown address', async () => {
    renderApp(normalUser, '/no-such-page')

    expect(await screen.findByText('Page not found', {}, LAZY_LOAD)).toBeInTheDocument()
  })
})
