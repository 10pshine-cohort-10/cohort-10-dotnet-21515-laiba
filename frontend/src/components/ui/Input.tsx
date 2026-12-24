import type { InputHTMLAttributes, Ref } from 'react'
import { cn } from '../../utils/cn'
import { FormField } from './FormField'
import { controlClasses, describedBy } from './styles'

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  id: string
  label: string
  error?: string
  hint?: string
  ref?: Ref<HTMLInputElement>
}

export function Input({ id, label, error, hint, required, className, ref, ...props }: InputProps) {
  return (
    <FormField id={id} label={label} error={error} hint={hint} required={required}>
      <input
        ref={ref}
        id={id}
        required={required}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, error, hint)}
        className={cn(controlClasses, 'h-10', className)}
        {...props}
      />
    </FormField>
  )
}
