import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { toApiError } from '../api/errors'

/**
 * Shows a failed submit's validation messages beside their fields and returns the messages for a form-level
 * alert: those that belong to none of `fields`, or the error's own message when nothing was shown at a field.
 */
export function applyServerErrors<TFields extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<TFields>,
  fields: readonly Path<TFields>[],
): string[] {
  const apiError = toApiError(error)
  const formMessages = [...apiError.formErrors]
  let shownAtField = false

  for (const [field, messages] of Object.entries(apiError.fieldErrors)) {
    const formField = fields.find((name) => name === field)
    if (formField) {
      // Move focus to the first field with a problem, as client-side validation does.
      setError(
        formField,
        { type: 'server', message: messages.join(' ') },
        { shouldFocus: !shownAtField },
      )
      shownAtField = true
    } else {
      formMessages.push(...messages)
    }
  }

  if (formMessages.length === 0 && !shownAtField) {
    formMessages.push(apiError.message)
  }

  return formMessages
}
