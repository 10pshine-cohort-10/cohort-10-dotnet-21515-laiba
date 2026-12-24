import { zodResolver } from '@hookform/resolvers/zod'
import { UserPlus } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import type { RegisterRequest } from '../../types/auth'
import { applyServerErrors } from '../../utils/formErrors'
import { PASSWORD_HINT } from './passwordHint'
import { registerSchema, type RegisterFormValues } from './schemas'

const FIELDS = ['name', 'email', 'password'] as const

interface RegisterFormProps {
  onSubmit: (request: RegisterRequest) => Promise<void>
}

export function RegisterForm({ onSubmit }: RegisterFormProps) {
  const [formErrors, setFormErrors] = useState<string[]>([])
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: { name: '', email: '', password: '', confirmPassword: '' },
  })

  const submit = handleSubmit(async ({ name, email, password }) => {
    setFormErrors([])
    try {
      await onSubmit({ name, email, password })
    } catch (error) {
      // A 409 (email already registered) has no field errors, so it lands in the form-level alert.
      setFormErrors(applyServerErrors(error, setError, FIELDS))
    }
  })

  return (
    <form onSubmit={submit} noValidate className="flex flex-col gap-4">
      {formErrors.length > 0 && <Alert>{formErrors.join(' ')}</Alert>}
      <Input
        id="register-name"
        label="Full name"
        autoComplete="name"
        error={errors.name?.message}
        {...register('name')}
      />
      <Input
        id="register-email"
        label="Email"
        type="email"
        autoComplete="email"
        error={errors.email?.message}
        {...register('email')}
      />
      <Input
        id="register-password"
        label="Password"
        type="password"
        autoComplete="new-password"
        hint={PASSWORD_HINT}
        error={errors.password?.message}
        {...register('password')}
      />
      <Input
        id="register-confirm-password"
        label="Confirm password"
        type="password"
        autoComplete="new-password"
        error={errors.confirmPassword?.message}
        {...register('confirmPassword')}
      />
      <Button
        type="submit"
        loading={isSubmitting}
        icon={<UserPlus aria-hidden="true" className="size-4" />}
      >
        Create account
      </Button>
    </form>
  )
}
