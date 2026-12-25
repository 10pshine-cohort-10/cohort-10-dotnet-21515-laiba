import { Link, useLocation } from 'react-router-dom'
import { Alert } from '../components/ui/Alert'
import { Card } from '../components/ui/Card'
import { LoginForm } from '../features/auth/LoginForm'
import { useAuth } from '../hooks/useAuth'
import { paths } from '../routes/paths'

export function LoginPage() {
  const { login, sessionExpired } = useAuth()
  const location = useLocation()

  return (
    <Card className="p-6">
      <h1 className="font-heading text-xl font-semibold text-text">Sign in</h1>
      <p className="mt-2 text-sm text-text-muted">Welcome back. Sign in to your workspace.</p>
      {sessionExpired && (
        <Alert tone="info" className="mt-4">
          Your session has ended. Please sign in again.
        </Alert>
      )}
      <div className="mt-6">
        <LoginForm onSubmit={login} />
      </div>
      <p className="mt-4 text-center text-sm">
        <Link to={paths.forgotPassword} className="font-medium text-primary hover:underline">
          Forgot your password?
        </Link>
      </p>
      <p className="mt-6 text-center text-sm text-text-muted">
        No account yet?{' '}
        <Link
          to={paths.register}
          state={location.state}
          className="font-medium text-primary hover:underline"
        >
          Create one
        </Link>
      </p>
    </Card>
  )
}
