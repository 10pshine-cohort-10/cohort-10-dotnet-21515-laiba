import { render, screen } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router-dom'
import { AuthContext, type AuthContextValue } from '../hooks/authContext'
import { adminUser, authFor, normalUser } from '../test/renderWithProviders'
import { GuestOnly, RequireAdmin, RequireAuth, RequireMember, RoleHome } from './guards'

const admin = authFor(adminUser)
const user = authFor(normalUser)
const anonymous = authFor(null)

type Entry = string | { pathname: string; state?: unknown }

function renderAt(entry: Entry, auth: AuthContextValue) {
  const router = createMemoryRouter(
    [
      { element: <GuestOnly />, children: [{ path: '/login', element: <p>Login page</p> }] },
      {
        element: <RequireAuth />,
        children: [
          { path: '/', element: <RoleHome /> },
          {
            element: <RequireAdmin />,
            children: [
              { path: '/admin/dashboard', element: <p>Admin overview</p> },
              { path: '/admin/tasks/new', element: <p>Create task form</p> },
            ],
          },
          {
            element: <RequireMember />,
            children: [{ path: '/my-tasks', element: <p>Member tasks</p> }],
          },
        ],
      },
    ],
    { initialEntries: [entry] },
  )
  render(
    <AuthContext.Provider value={auth}>
      <RouterProvider router={router} />
    </AuthContext.Provider>,
  )
  return router
}

describe('route guards', () => {
  it('sends an anonymous visitor to sign-in and remembers where they were going', () => {
    const router = renderAt('/my-tasks?status=Pending', anonymous)

    expect(screen.getByText('Login page')).toBeInTheDocument()
    expect(router.state.location.state).toEqual({ from: '/my-tasks?status=Pending' })
  })

  it('does not remember the page after the user signed out on purpose', () => {
    const router = renderAt('/admin/tasks/new', authFor(null, { signedOut: true }))

    expect(screen.getByText('Login page')).toBeInTheDocument()
    expect(router.state.location.state).toBeNull()
  })

  it('shows a spinner while the profile loads', () => {
    renderAt('/my-tasks', authFor(null, { status: 'loading' }))

    expect(screen.getByRole('status')).toHaveTextContent('Loading your account')
  })

  describe('role home', () => {
    it('sends an Admin from / to the Admin overview', () => {
      const router = renderAt('/', admin)

      expect(screen.getByText('Admin overview')).toBeInTheDocument()
      expect(router.state.location.pathname).toBe('/admin/dashboard')
    })

    it('sends a User from / to their tasks', () => {
      const router = renderAt('/', user)

      expect(screen.getByText('Member tasks')).toBeInTheDocument()
      expect(router.state.location.pathname).toBe('/my-tasks')
    })
  })

  describe('after signing in', () => {
    it('sends an Admin to the Admin overview', () => {
      const router = renderAt('/login', admin)

      expect(router.state.location.pathname).toBe('/admin/dashboard')
    })

    it('sends a User to their tasks', () => {
      const router = renderAt('/login', user)

      expect(router.state.location.pathname).toBe('/my-tasks')
    })

    it('returns to the page that asked for sign-in', () => {
      const router = renderAt({ pathname: '/login', state: { from: '/my-tasks?page=2' } }, user)

      expect(screen.getByText('Member tasks')).toBeInTheDocument()
      expect(router.state.location.search).toBe('?page=2')
    })

    it('never sends a User into the Admin portal, even when it was the page they asked for', () => {
      const router = renderAt({ pathname: '/login', state: { from: '/admin/tasks/new' } }, user)

      expect(router.state.location.pathname).toBe('/my-tasks')
      expect(screen.queryByText('Create task form')).not.toBeInTheDocument()
    })

    it('ignores a return path that leaves the app', () => {
      const router = renderAt({ pathname: '/login', state: { from: '//evil.example' } }, user)

      expect(router.state.location.pathname).toBe('/my-tasks')
    })
  })

  describe('Admin portal', () => {
    it('opens for an Admin', () => {
      renderAt('/admin/tasks/new', admin)

      expect(screen.getByText('Create task form')).toBeInTheDocument()
    })

    it('shows a User the no-access page instead', () => {
      renderAt('/admin/tasks/new', user)

      expect(screen.getByText("You don't have access to this page")).toBeInTheDocument()
      expect(screen.queryByText('Create task form')).not.toBeInTheDocument()
    })
  })

  describe('member portal', () => {
    it('opens for a User', () => {
      renderAt('/my-tasks', user)

      expect(screen.getByText('Member tasks')).toBeInTheDocument()
    })

    it('sends an Admin to the Admin overview', () => {
      const router = renderAt('/my-tasks', admin)

      expect(router.state.location.pathname).toBe('/admin/dashboard')
    })
  })
})
