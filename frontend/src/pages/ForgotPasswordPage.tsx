import { MailCheck } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Card } from '../components/ui/Card'
import { forgotPasswordRequest } from '../features/auth/api'
import { ForgotPasswordForm } from '../features/auth/ForgotPasswordForm'
import { paths } from '../routes/paths'

export function ForgotPasswordPage() {
  const [sentTo, setSentTo] = useState<string | null>(null)

  return (
    <Card className="p-6">
      {sentTo === null ? (
        <>
          <h1 className="font-heading text-xl font-semibold text-text">Forgot your password?</h1>
          <p className="mt-2 text-sm text-text-muted">
            Enter the email you sign in with and we'll send you a link to choose a new password.
          </p>
          <div className="mt-6">
            <ForgotPasswordForm
              onSubmit={async ({ email }) => {
                await forgotPasswordRequest({ email })
                setSentTo(email)
              }}
            />
          </div>
        </>
      ) : (
        <div role="status" className="flex flex-col items-center text-center">
          <span className="flex size-12 items-center justify-center rounded-full bg-primary/10 text-primary">
            <MailCheck aria-hidden="true" className="size-6" />
          </span>
          <h1 className="mt-4 font-heading text-xl font-semibold text-text">Check your email</h1>
          {/* Worded the same whether or not the account exists, as the backend's answer is. */}
          <p className="mt-2 text-sm text-text-muted">
            If an account exists for{' '}
            <span className="font-medium break-all text-text">{sentTo}</span>, we've sent a link to
            reset its password. The link works once and expires soon.
          </p>
          <p className="mt-4 text-xs text-text-muted">
            Nothing arrived? Check your spam folder, or{' '}
            <button
              type="button"
              onClick={() => setSentTo(null)}
              className="font-medium text-primary hover:underline"
            >
              try again
            </button>
            .
          </p>
        </div>
      )}
      <p className="mt-6 text-center text-sm text-text-muted">
        Remembered it?{' '}
        <Link to={paths.login} className="font-medium text-primary hover:underline">
          Back to sign in
        </Link>
      </p>
    </Card>
  )
}
