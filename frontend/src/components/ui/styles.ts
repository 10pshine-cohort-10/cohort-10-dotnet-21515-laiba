import { cn } from '../../utils/cn'

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'danger'
export type ButtonSize = 'sm' | 'md'

const buttonBase =
  'inline-flex items-center justify-center gap-2 rounded-sm font-medium whitespace-nowrap ' +
  'transition-colors duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 ' +
  'focus-visible:outline-primary disabled:cursor-not-allowed disabled:opacity-60'

const buttonVariants: Record<ButtonVariant, string> = {
  primary: 'bg-primary text-on-primary hover:bg-primary/90',
  secondary: 'border border-border bg-surface text-text hover:bg-surface-2',
  ghost: 'text-text-muted hover:bg-surface-2 hover:text-text',
  danger: 'bg-danger text-on-primary hover:bg-danger/90',
}

const buttonSizes: Record<ButtonSize, string> = {
  sm: 'h-8 px-2 text-sm',
  md: 'h-10 px-4 text-sm',
}

/** Button classes, shared by `<Button>` and router links styled as buttons. */
export function buttonClasses(
  variant: ButtonVariant = 'primary',
  size: ButtonSize = 'md',
  className?: string,
) {
  return cn(buttonBase, buttonVariants[variant], buttonSizes[size], className)
}

/** Classes shared by text inputs, selects and textareas. */
export const controlClasses =
  'w-full rounded-sm border border-border bg-surface px-4 text-sm text-text placeholder:text-text-muted ' +
  'transition-colors duration-150 focus:border-primary focus:outline-2 focus:outline-primary/30 ' +
  'disabled:cursor-not-allowed disabled:bg-surface-2 aria-invalid:border-danger'

/** The `aria-describedby` value matching what `<FormField>` renders for a control. */
export function describedBy(id: string, error?: string, hint?: string): string | undefined {
  if (error) {
    return `${id}-error`
  }
  return hint ? `${id}-hint` : undefined
}
