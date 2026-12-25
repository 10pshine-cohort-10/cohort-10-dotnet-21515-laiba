import { zodResolver } from '@hookform/resolvers/zod'
import { Mail } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { applyServerErrors } from '../../utils/formErrors'
import { forgotPasswordSchema, type ForgotPasswordFormValues } from './schemas'

const FIELDS = ['email'] as const

interface ForgotPasswordFormProps {
  onSubmit: (values: ForgotPasswordFormValues) => Promise<void>
}

export function ForgotPasswordForm({ onSubmit }: ForgotPasswordFormProps) {
  const [formErrors, setFormErrors] = useState<string[]>([])
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ForgotPasswordFormValues>({
    resolver: zodResolver(forgotPasswordSchema),
    defaultValues: { email: '' },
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
        id="forgot-email"
        label="Email"
        type="email"
        autoComplete="email"
        error={errors.email?.message}
        {...register('email')}
      />
      <Button
        type="submit"
        loading={isSubmitting}
        icon={<Mail aria-hidden="true" className="size-4" />}
      >
        Send reset link
      </Button>
    </form>
  )
}
