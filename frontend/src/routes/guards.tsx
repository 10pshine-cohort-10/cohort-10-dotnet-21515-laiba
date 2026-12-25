import { LogOut } from 'lucide-react'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { Button } from '../components/ui/Button'
import { ErrorState } from '../components/ui/ErrorState'
import { Spinner } from '../components/ui/Spinner'
import { useAuth } from '../hooks/useAuth'
import { ForbiddenPage } from '../pages/ForbiddenPage'
import { homePath, isAdminPath, paths, returnPath, type ReturnState } from './paths'

function FullPageSpinner() {
  return (
    <div className="flex min-h-svh items-center justify-center">
      <Spinner label="Loading your account" />
    </div>
  )
}

/** Signed-in users only; anyone else goes to sign-in and comes back here afterwards. */
export function RequireAuth() {
  const { status, signedOut, logout, retry } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return <FullPageSpinner />
  }

  if (status === 'error') {
    return (
      <div className="flex min-h-svh flex-col items-center justify-center gap-4">
        <ErrorState
          message="Your account could not be loaded. Check that the server is running."
          onRetry={retry}
        />
        <Button
          variant="ghost"
          icon={<LogOut aria-hidden="true" className="size-4" />}
          onClick={logout}
        >
          Sign out
        </Button>
      </div>
    )
  }

  if (status === 'anonymous') {
    // Come back here after signing in, unless the user signed out on purpose: the next person to sign in
    // (perhaps without access to this page) should start from their own home page.
    const state: ReturnState | undefined = signedOut
      ? undefined
      : { from: `${location.pathname}${location.search}` }
    return <Navigate to={paths.login} replace state={state} />
  }

  return <Outlet />
}

/** The Admin portal. Must sit inside {@link RequireAuth}. The backend enforces the same rule on every call. */
export function RequireAdmin() {
  const { isAdmin } = useAuth()
  return isAdmin ? <Outlet /> : <ForbiddenPage />
}

/**
 * The member portal. An Admin is never assigned tasks (the backend accepts only User accounts as assignees),
 * so an Admin who opens it is sent to the Admin portal instead. Must sit inside {@link RequireAuth}.
 */
export function RequireMember() {
  const { isAdmin } = useAuth()
  return isAdmin ? <Navigate to={paths.admin.dashboard} replace /> : <Outlet />
}

/** `/`: each role's home page. Must sit inside {@link RequireAuth}. */
export function RoleHome() {
  const { user } = useAuth()
  return user ? <Navigate to={homePath(user.role)} replace /> : null
}

/**
 * Sign-in and registration: a signed-in user is sent on, to the page that asked them to sign in or to their
 * role's home page. This is also what moves the user on after a successful sign-in.
 */
export function GuestOnly() {
  const { status, user } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return <FullPageSpinner />
  }

  if (status !== 'authenticated' || !user) {
    return <Outlet />
  }

  const home = homePath(user.role)
  const target = returnPath(location.state, home)
  // A page remembered from someone else's session may be in the Admin portal; a User starts at home instead.
  return <Navigate to={user.role !== 'Admin' && isAdminPath(target) ? home : target} replace />
}
