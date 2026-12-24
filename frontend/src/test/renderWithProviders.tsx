import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { createMemoryRouter, RouterProvider, type RouteObject } from 'react-router-dom'
import { ToastProvider } from '../components/ui/Toast'
import { AuthContext, type AuthContextValue } from '../hooks/authContext'
import type { Task } from '../types/task'
import type { User } from '../types/user'

export const adminUser: User = {
  id: 'a0000000-0000-4000-8000-000000000001',
  name: 'Ada Admin',
  email: 'ada@example.com',
  role: 'Admin',
}
export const normalUser: User = {
  id: 'b0000000-0000-4000-8000-000000000002',
  name: 'Uma User',
  email: 'uma@example.com',
  role: 'User',
}

export function authFor(
  user: User | null,
  overrides: Partial<AuthContextValue> = {},
): AuthContextValue {
  return {
    status: user ? 'authenticated' : 'anonymous',
    user,
    isAdmin: user?.role === 'Admin',
    sessionExpired: false,
    signedOut: false,
    login: vi.fn(),
    register: vi.fn(),
    logout: vi.fn(),
    renewSession: vi.fn(),
    retry: vi.fn(),
    ...overrides,
  }
}

export function makeTask(overrides: Partial<Task> = {}): Task {
  return {
    id: 'd0000000-0000-4000-8000-000000000001',
    title: 'Write report',
    description: 'Quarterly numbers',
    status: 'Pending',
    priority: 'High',
    dueDate: '2999-12-20',
    categoryId: 'c0000000-0000-4000-8000-000000000001',
    categoryName: 'Work',
    assignedToUserId: normalUser.id,
    assignedToName: normalUser.name,
    createdByUserId: adminUser.id,
    createdAtUtc: '2026-12-01T09:30:00Z',
    updatedAtUtc: '2026-12-02T14:05:12Z',
    ...overrides,
  }
}

interface RenderOptions {
  user?: User | null
  path?: string
  initialEntry?: string | { pathname: string; search?: string; state?: unknown }
  /** Extra routes, e.g. the pages a test navigates to. */
  routes?: RouteObject[]
  /** Replaces parts of the auth context, e.g. spies for `logout` or `renewSession`. */
  auth?: Partial<AuthContextValue>
}

/** Renders `element` at `path` with a fresh query cache, a signed-in user, toasts and a memory router. */
export function renderWithProviders(element: ReactElement, options: RenderOptions = {}) {
  const { user = adminUser, path = '/', initialEntry = path, routes = [], auth = {} } = options
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  const router = createMemoryRouter([{ path, element }, ...routes], {
    initialEntries: [initialEntry],
  })

  render(
    <QueryClientProvider client={queryClient}>
      <AuthContext.Provider value={authFor(user, auth)}>
        <ToastProvider>
          <RouterProvider router={router} />
        </ToastProvider>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )

  return { router, queryClient }
}
