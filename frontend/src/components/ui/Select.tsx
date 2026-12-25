import type { Ref, SelectHTMLAttributes } from 'react'
import { cn } from '../../utils/cn'
import { FormField } from './FormField'
import { controlClasses, describedBy } from './styles'

export interface SelectOption {
  value: string
  label: string
}

interface SelectProps extends SelectHTMLAttributes<HTMLSelectElement> {
  id: string
  label: string
  options: readonly SelectOption[]
  /** Text of a first, empty-valued option (e.g. "All statuses"); left out when not given. */
  placeholder?: string
  error?: string
  hint?: string
  ref?: Ref<HTMLSelectElement>
}

export function Select({
  id,
  label,
  options,
  placeholder,
  error,
  hint,
  required,
  className,
  ref,
  ...props
}: SelectProps) {
  return (
    <FormField id={id} label={label} error={error} hint={hint} required={required}>
      <select
        ref={ref}
        id={id}
        required={required}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, error, hint)}
        className={cn(controlClasses, 'h-10 pr-8', className)}
        {...props}
      >
        {placeholder !== undefined && <option value="">{placeholder}</option>}
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </FormField>
  )
}
