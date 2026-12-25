import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { applyServerErrors } from '../../utils/formErrors'
import { useRequestEmailChange } from './api'
import { changeEmailSchema, type ChangeEmailFormValues } from './schemas'

const FIELDS = ['newEmail', 'currentPassword'] as const
const EMPTY: ChangeEmailFormValues = { newEmail: '', currentPassword: '' }

interface ChangeEmailFormProps {
  currentEmail: string
  onClose: () => void
}

/**
 * Asks for a confirmation link at the new address. The sign-in email changes only when the link is opened,
 * so a mistyped address or someone at an unlocked computer cannot take the account over.
 */
export function ChangeEmailForm({ currentEmail, onClose }: ChangeEmailFormProps) {
  const request = useRequestEmailChange()
  const [sentTo, setSentTo] = useState<string | null>(null)
  const [formErrors, setFormErrors] = useState<string[]>([])
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ChangeEmailFormValues>({
    resolver: zodResolver(changeEmailSchema),
    defaultValues: EMPTY,
  })

  const submit = handleSubmit(async (values) => {
    setFormErrors([])
    try {
      await request.mutateAsync(values)
      setSentTo(values.newEmail)
    } catch (error) {
      setFormErrors(applyServerErrors(error, setError, FIELDS))
    }
  })

  if (sentTo) {
    return (
      <div className="flex flex-col gap-4">
        <Alert tone="info">
          We sent a confirmation link to <span className="font-medium break-all">{sentTo}</span>.
          You keep signing in with <span className="font-medium break-all">{currentEmail}</span>{' '}
          until you open it.
        </Alert>
        <div className="flex justify-end">
          <Button variant="secondary" onClick={onClose}>
            Done
          </Button>
        </div>
      </div>
    )
  }

  return (
    <form onSubmit={submit} noValidate className="flex flex-col gap-4">
      {formErrors.length > 0 && <Alert>{formErrors.join(' ')}</Alert>}
      <Input
        id="email-new"
        label="New email"
        type="email"
        autoComplete="email"
        error={errors.newEmail?.message}
        {...register('newEmail')}
      />
      <Input
        id="email-password"
        label="Current password"
        type="password"
        autoComplete="current-password"
        error={errors.currentPassword?.message}
        {...register('currentPassword')}
      />
      <div className="flex flex-wrap justify-end gap-2">
        <Button variant="secondary" disabled={isSubmitting} onClick={onClose}>
          Cancel
        </Button>
        <Button type="submit" loading={isSubmitting}>
          Send confirmation link
        </Button>
      </div>
    </form>
  )
}
