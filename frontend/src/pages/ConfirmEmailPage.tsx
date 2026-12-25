import { useMutation } from '@tanstack/react-query'
import { MailCheck } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '../components/ui/Alert'
import { Button } from '../components/ui/Button'
import { Card } from '../components/ui/Card'
import { buttonClasses } from '../components/ui/styles'
import { confirmEmailChangeRequest } from '../features/auth/api'
import { isInvalidLinkError } from '../features/auth/linkErrors'
import { LinkProblem } from '../features/auth/LinkProblem'
import { LinkSuccess } from '../features/auth/LinkSuccess'
import { linkKey, useLinkValues } from '../features/auth/useLinkValues'
import { useAuth } from '../hooks/useAuth'
import { paths } from '../routes/paths'

const LINK_KEYS = ['userId', 'email', 'token'] as const

/**
 * Confirms a new sign-in email. The change waits for a click rather than happening on load, so a mail
 * scanner opening the link cannot use it up.
 */
export function ConfirmEmailPage() {
  const link = useLinkValues(LINK_KEYS)
  // A new link pasted into this tab starts afresh instead of keeping the previous link's outcome.
  return <ConfirmEmail key={linkKey(link)} link={link} />
}

type ConfirmLink = Record<(typeof LINK_KEYS)[number], string> | null

function ConfirmEmail({ link }: { link: ConfirmLink }) {
  const { status, logout } = useAuth()
  const [invalid, setInvalid] = useState(link === null)
  const confirm = useMutation({
    mutationFn: confirmEmailChangeRequest,
    onSuccess: () => {
      // The change ends every session; sign this tab out now rather than on its next request.
      if (status === 'authenticated') {
        logout()
      }
    },
    onError: (error) => setInvalid(isInvalidLinkError(error)),
  })

  let content
  if (invalid || !link) {
    content = (
      <LinkProblem
        title="This confirmation link doesn't work"
        action={
          <Link to={paths.login} className={buttonClasses('secondary')}>
            Go to sign in
          </Link>
        }
      >
        It is incomplete, has expired or was already used. Request the email change again from your
        profile.
      </LinkProblem>
    )
  } else if (confirm.isSuccess) {
    content = (
      <LinkSuccess
        title="Your email has been changed"
        action={
          <Link to={paths.login} className={buttonClasses('primary')}>
            Sign in
          </Link>
        }
      >
        From now on, sign in with{' '}
        <span className="font-medium break-all text-text">{link.email}</span>. You've been signed
        out everywhere.
      </LinkSuccess>
    )
  } else {
    content = (
      <div className="flex flex-col items-center text-center">
        <span className="flex size-12 items-center justify-center rounded-full bg-primary/10 text-primary">
          <MailCheck aria-hidden="true" className="size-6" />
        </span>
        <h1 className="mt-4 font-heading text-xl font-semibold text-text">
          Confirm your new email
        </h1>
        <p className="mt-2 text-sm text-text-muted">
          Use <span className="font-medium break-all text-text">{link.email}</span> to sign in from
          now on?
        </p>
        {confirm.isError && <Alert className="mt-4 text-left">{confirm.error.message}</Alert>}
        <Button
          className="mt-6"
          loading={confirm.isPending}
          onClick={() =>
            confirm.mutate({ userId: link.userId, newEmail: link.email, token: link.token })
          }
        >
          Confirm email
        </Button>
      </div>
    )
  }

  return <Card className="p-6">{content}</Card>
}
