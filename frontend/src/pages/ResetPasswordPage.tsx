import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Card } from '../components/ui/Card'
import { buttonClasses } from '../components/ui/styles'
import { resetPasswordRequest } from '../features/auth/api'
import { isInvalidLinkError } from '../features/auth/linkErrors'
import { LinkProblem } from '../features/auth/LinkProblem'
import { LinkSuccess } from '../features/auth/LinkSuccess'
import { ResetPasswordForm } from '../features/auth/ResetPasswordForm'
import { linkKey, useLinkValues } from '../features/auth/useLinkValues'
import { paths } from '../routes/paths'

const LINK_KEYS = ['userId', 'token'] as const

type Outcome = 'form' | 'invalid' | 'done'
type ResetLink = Record<(typeof LINK_KEYS)[number], string> | null

export function ResetPasswordPage() {
  const link = useLinkValues(LINK_KEYS)
  // A new link pasted into this tab starts afresh instead of keeping the previous link's outcome.
  return <ResetPassword key={linkKey(link)} link={link} />
}

function ResetPassword({ link }: { link: ResetLink }) {
  const [outcome, setOutcome] = useState<Outcome>(link ? 'form' : 'invalid')

  const requestNewLink = (
    <Link to={paths.forgotPassword} className={buttonClasses('primary')}>
      Request a new link
    </Link>
  )

  return (
    <Card className="p-6">
      {outcome === 'invalid' && (
        <LinkProblem title="This reset link doesn't work" action={requestNewLink}>
          It is incomplete, has expired or was already used. Reset links work once and expire after
          a short time.
        </LinkProblem>
      )}
      {outcome === 'done' && (
        <LinkSuccess
          title="Your password has been changed"
          action={
            <Link to={paths.login} className={buttonClasses('primary')}>
              Sign in
            </Link>
          }
        >
          For your security you've been signed out everywhere. Sign in with your new password.
        </LinkSuccess>
      )}
      {outcome === 'form' && link && (
        <>
          <h1 className="font-heading text-xl font-semibold text-text">Choose a new password</h1>
          <p className="mt-2 text-sm text-text-muted">
            Pick a password you don't use anywhere else.
          </p>
          <div className="mt-6">
            <ResetPasswordForm
              onSubmit={async ({ newPassword }) => {
                try {
                  await resetPasswordRequest({
                    userId: link.userId,
                    token: link.token,
                    newPassword,
                  })
                  setOutcome('done')
                } catch (error) {
                  if (isInvalidLinkError(error)) {
                    setOutcome('invalid')
                    return
                  }
                  throw error
                }
              }}
            />
          </div>
        </>
      )}
    </Card>
  )
}
