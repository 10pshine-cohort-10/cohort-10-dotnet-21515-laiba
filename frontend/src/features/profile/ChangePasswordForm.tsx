import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { useToast } from '../../components/ui/toastContext'
import { useAuth } from '../../hooks/useAuth'
import { applyServerErrors } from '../../utils/formErrors'
import { PASSWORD_HINT } from '../auth/passwordHint'
import { useChangePassword } from './api'
import { changePasswordSchema, type ChangePasswordFormValues } from './schemas'

const FIELDS = ['currentPassword', 'newPassword', 'confirmPassword'] as const
const EMPTY: ChangePasswordFormValues = {
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
}

export function ChangePasswordForm() {
  const { renewSession } = useAuth()
  const { showToast } = useToast()
  const change = useChangePassword()
  const [formErrors, setFormErrors] = useState<string[]>([])
  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: EMPTY,
  })

  const submit = handleSubmit(async ({ currentPassword, newPassword }) => {
    setFormErrors([])
    try {
      // Every other session ends; this one continues with the token the change returns.
      renewSession(await change.mutateAsync({ currentPassword, newPassword }))
      reset(EMPTY)
      showToast('Password changed. You were signed out on your other devices.', 'success')
    } catch (error) {
      setFormErrors(applyServerErrors(error, setError, FIELDS))
    }
  })

  return (
    <form onSubmit={submit} noValidate className="flex flex-col gap-4">
      {formErrors.length > 0 && <Alert>{formErrors.join(' ')}</Alert>}
      <Input
        id="password-current"
        label="Current password"
        type="password"
        autoComplete="current-password"
        error={errors.currentPassword?.message}
        {...register('currentPassword')}
      />
      <Input
        id="password-new"
        label="New password"
        type="password"
        autoComplete="new-password"
        hint={PASSWORD_HINT}
        error={errors.newPassword?.message}
        {...register('newPassword')}
      />
      <Input
        id="password-confirm"
        label="Confirm new password"
        type="password"
        autoComplete="new-password"
        error={errors.confirmPassword?.message}
        {...register('confirmPassword')}
      />
      <div className="flex flex-wrap justify-end gap-2">
        <Button
          variant="secondary"
          disabled={!isDirty || isSubmitting}
          onClick={() => {
            reset(EMPTY)
            setFormErrors([])
          }}
        >
          Cancel
        </Button>
        <Button type="submit" loading={isSubmitting}>
          Change password
        </Button>
      </div>
    </form>
  )
}
