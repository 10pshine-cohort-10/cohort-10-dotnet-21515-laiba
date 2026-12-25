import { zodResolver } from '@hookform/resolvers/zod'
import { KeyRound } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { applyServerErrors } from '../../utils/formErrors'
import { PASSWORD_HINT } from './passwordHint'
import { resetPasswordSchema, type ResetPasswordFormValues } from './schemas'

const FIELDS = ['newPassword', 'confirmPassword'] as const

interface ResetPasswordFormProps {
  onSubmit: (values: ResetPasswordFormValues) => Promise<void>
}

export function ResetPasswordForm({ onSubmit }: ResetPasswordFormProps) {
  const [formErrors, setFormErrors] = useState<string[]>([])
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ResetPasswordFormValues>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: { newPassword: '', confirmPassword: '' },
  })

  const submit = handleSubmit(async (values) => {
    setFormErrors([])
    try {
      await onSubmit(values)
    } catch (error) {
      setFormErrors(applyServerErrors(error, setError, FIELDS))
    }
  })

  return (
    <form onSubmit={submit} noValidate className="flex flex-col gap-4">
      {formErrors.length > 0 && <Alert>{formErrors.join(' ')}</Alert>}
      <Input
        id="reset-new-password"
        label="New password"
        type="password"
        autoComplete="new-password"
        hint={PASSWORD_HINT}
        error={errors.newPassword?.message}
        {...register('newPassword')}
      />
      <Input
        id="reset-confirm-password"
        label="Confirm new password"
        type="password"
        autoComplete="new-password"
        error={errors.confirmPassword?.message}
        {...register('confirmPassword')}
      />
      <Button
        type="submit"
        loading={isSubmitting}
        icon={<KeyRound aria-hidden="true" className="size-4" />}
      >
        Set new password
      </Button>
    </form>
  )
}
