import { zodResolver } from '@hookform/resolvers/zod'
import { LogIn } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { useForm } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { applyServerErrors } from '../../utils/formErrors'
import { loginSchema, type LoginFormValues } from './schemas'

const FIELDS = ['email', 'password'] as const

interface LoginFormProps {
  onSubmit: (values: LoginFormValues) => Promise<void>
}

export function LoginForm({ onSubmit }: LoginFormProps) {
  const [formErrors, setFormErrors] = useState<string[]>([])
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  })

  // Editing a field clears a message about the last attempt, which may no longer apply.
  const clearFormErrors = () => setFormErrors((current) => (current.length === 0 ? current : []))

  const submitValid = handleSubmit(async (values) => {
    try {
      await onSubmit(values)
    } catch (error) {
      // A 401 ("Invalid email or password.") has no field errors, so it lands in the form-level alert.
      setFormErrors(applyServerErrors(error, setError, FIELDS))
    }
  })

  // A new attempt clears the last attempt's message, also when the form then fails validation.
  const submit = (event: FormEvent<HTMLFormElement>) => {
    clearFormErrors()
    return submitValid(event)
  }

  return (
    <form onSubmit={submit} noValidate className="flex flex-col gap-4">
      {formErrors.length > 0 && <Alert>{formErrors.join(' ')}</Alert>}
      <Input
        id="login-email"
        label="Email"
        type="email"
        autoComplete="email"
        error={errors.email?.message}
        required
        {...register('email', { onChange: clearFormErrors })}
      />
      <Input
        id="login-password"
        label="Password"
        type="password"
        autoComplete="current-password"
        error={errors.password?.message}
        required
        {...register('password', { onChange: clearFormErrors })}
      />
      <Button
        type="submit"
        loading={isSubmitting}
        icon={<LogIn aria-hidden="true" className="size-4" />}
      >
        Sign in
      </Button>
    </form>
  )
}
