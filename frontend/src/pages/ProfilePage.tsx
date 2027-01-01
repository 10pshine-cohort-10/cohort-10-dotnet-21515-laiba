import { KeyRound, LogOut, Mail, ShieldCheck, UserRound } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { Badge } from '../components/ui/Badge'
import { Button } from '../components/ui/Button'
import { Card } from '../components/ui/Card'
import { ErrorState } from '../components/ui/ErrorState'
import { Skeleton } from '../components/ui/Skeleton'
import { useProfile } from '../features/profile/api'
import { AvatarEditor } from '../features/profile/AvatarEditor'
import { ChangeEmailForm } from '../features/profile/ChangeEmailForm'
import { ChangePasswordForm } from '../features/profile/ChangePasswordForm'
import { ProfileDetailsForm } from '../features/profile/ProfileDetailsForm'
import { useAuth } from '../hooks/useAuth'
import { PageHeader } from '../layouts/PageHeader'
import type { Profile } from '../types/profile'
import { formatDateOfTimestamp } from '../utils/date'

const permissions = {
  Admin: [
    'Create tasks and assign them to team members',
    'Edit, reassign and delete any task',
    'Change the status of any task',
    'View all tasks, team members and categories',
    "Change any account's role",
  ],
  User: ['View the tasks assigned to you', 'Update the status of your tasks'],
} as const

function Section({
  title,
  description,
  icon,
  children,
}: {
  title: string
  description?: string
  icon: ReactNode
  children: ReactNode
}) {
  const id = `profile-section-${title.toLowerCase().replaceAll(' ', '-')}`
  return (
    <Card role="region" aria-labelledby={id} className="p-6">
      <h2 id={id} className="flex items-center gap-2 text-sm font-semibold text-text">
        <span aria-hidden="true" className="text-primary [&_svg]:size-4">
          {icon}
        </span>
        {title}
      </h2>
      {description && <p className="mt-1 text-sm text-text-muted">{description}</p>}
      <div className="mt-6">{children}</div>
    </Card>
  )
}

function Fact({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid gap-1 py-3 sm:grid-cols-3 sm:gap-4">
      <dt className="text-sm text-text-muted">{label}</dt>
      <dd className="text-sm font-medium break-words text-text sm:col-span-2">{children}</dd>
    </div>
  )
}

function AccountSection({ profile }: { profile: Profile }) {
  const [changingEmail, setChangingEmail] = useState(false)
  return (
    <Section title="Account" description="Your sign-in email and role." icon={<Mail />}>
      <dl className="-my-3 divide-y divide-border">
        <Fact label="Email">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span className="break-all">{profile.email}</span>
            {!changingEmail && (
              <Button size="sm" variant="secondary" onClick={() => setChangingEmail(true)}>
                Change email
              </Button>
            )}
          </div>
        </Fact>
        <Fact label="Role">
          <span className="flex flex-wrap items-center gap-2">
            <Badge tone={profile.role === 'Admin' ? 'primary' : 'neutral'}>{profile.role}</Badge>
            <span className="text-xs font-normal text-text-muted">
              {profile.role === 'Admin'
                ? 'Roles are changed in User management.'
                : 'Only an Admin can change your role.'}
            </span>
          </span>
        </Fact>
        <Fact label="Member since">
          {profile.createdAtUtc ? formatDateOfTimestamp(profile.createdAtUtc) : 'Not recorded'}
        </Fact>
      </dl>
      {changingEmail && (
        <div className="mt-6 border-t border-border pt-6">
          <ChangeEmailForm currentEmail={profile.email} onClose={() => setChangingEmail(false)} />
        </div>
      )}
    </Section>
  )
}

function ProfileSkeleton() {
  return (
    <div aria-busy="true" aria-label="Loading your profile" className="flex flex-col gap-6">
      <Skeleton className="h-36 w-full" />
      <div className="grid gap-6 lg:grid-cols-2">
        <Skeleton className="h-80 w-full" />
        <Skeleton className="h-80 w-full" />
      </div>
    </div>
  )
}

export function ProfilePage() {
  const { logout } = useAuth()
  const profile = useProfile()

  let content
  if (profile.isPending) {
    content = <ProfileSkeleton />
  } else if (profile.isError) {
    content = (
      <ErrorState
        title="Your profile could not be loaded"
        message={profile.error.message}
        onRetry={() => void profile.refetch()}
        retrying={profile.isFetching}
      />
    )
  } else {
    const data = profile.data
    content = (
      <>
        <Card className="flex flex-col gap-6 p-6 md:flex-row md:items-center md:justify-between">
          <AvatarEditor profile={data} />
          <div className="min-w-0 text-center md:text-right">
            <h2 className="font-heading text-lg font-semibold break-words text-text">
              {data.name}
            </h2>
            <p className="text-sm break-all text-text-muted">{data.email}</p>
            <div className="mt-2">
              <Badge tone={data.role === 'Admin' ? 'primary' : 'neutral'}>{data.role}</Badge>
            </div>
          </div>
        </Card>

        <div className="grid items-start gap-6 lg:grid-cols-2">
          <Section
            title="Personal information"
            description="How you appear to the rest of the team."
            icon={<UserRound />}
          >
            <ProfileDetailsForm profile={data} />
          </Section>
          <div className="flex flex-col gap-6">
            <AccountSection profile={data} />
            <Section
              title="Password"
              description="Changing it signs you out on every other device."
              icon={<KeyRound />}
            >
              <ChangePasswordForm />
            </Section>
          </div>
        </div>

        <div className="grid items-start gap-6 md:grid-cols-2">
          <Section title="Permissions" icon={<ShieldCheck />}>
            <ul className="flex flex-col gap-2">
              {permissions[data.role].map((permission) => (
                <li key={permission} className="flex gap-2 text-sm text-text">
                  <span
                    aria-hidden="true"
                    className="mt-2 size-1.5 shrink-0 rounded-full bg-primary"
                  />
                  {permission}
                </li>
              ))}
            </ul>
          </Section>
          <Section title="Session" icon={<LogOut />}>
            <p className="text-sm text-text-muted">
              You stay signed in on this device until your session expires or you sign out.
            </p>
            <div className="mt-4">
              <Button
                variant="secondary"
                icon={<LogOut aria-hidden="true" className="size-4" />}
                onClick={logout}
              >
                Sign out
              </Button>
            </div>
          </Section>
        </div>
      </>
    )
  }

  return (
    <div className="flex max-w-5xl flex-col gap-6">
      <PageHeader
        title="Profile"
        description="Your details, picture, password and sign-in email."
      />
      {content}
    </div>
  )
}
