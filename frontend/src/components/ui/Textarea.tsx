import type { Ref, TextareaHTMLAttributes } from 'react'
import { cn } from '../../utils/cn'
import { FormField } from './FormField'
import { controlClasses, describedBy } from './styles'

interface TextareaProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  id: string
  label: string
  error?: string
  hint?: string
  ref?: Ref<HTMLTextAreaElement>
}

export function Textarea({
  id,
  label,
  error,
  hint,
  required,
  className,
  ref,
  ...props
}: TextareaProps) {
  return (
    <FormField id={id} label={label} error={error} hint={hint} required={required}>
      <textarea
        ref={ref}
        id={id}
        required={required}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, error, hint)}
        className={cn(controlClasses, 'min-h-32 py-2', className)}
        {...props}
      />
    </FormField>
  )
}
