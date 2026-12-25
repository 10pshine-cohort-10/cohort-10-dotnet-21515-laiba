import { Link, useLocation } from 'react-router-dom'
import { Card } from '../components/ui/Card'
import { RegisterForm } from '../features/auth/RegisterForm'
import { useAuth } from '../hooks/useAuth'
import { paths } from '../routes/paths'

export function RegisterPage() {
  const { register } = useAuth()
  const location = useLocation()

  return (
    <Card className="p-6">
      <h1 className="font-heading text-xl font-semibold text-text">Create your account</h1>
      <p className="mt-2 text-sm text-text-muted">
        New accounts can view and update the tasks an Admin assigns to them.
      </p>
      <div className="mt-6">
        <RegisterForm onSubmit={register} />
      </div>
      <p className="mt-6 text-center text-sm text-text-muted">
        Already have an account?{' '}
        <Link
          to={paths.login}
          state={location.state}
          className="font-medium text-primary hover:underline"
        >
          Sign in
        </Link>
      </p>
    </Card>
  )
}
