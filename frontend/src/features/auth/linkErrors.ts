import { toApiError } from '../../api/errors'

/** Whether a failed link submission means the link itself is invalid, expired or already used. */
export function isInvalidLinkError(error: unknown): boolean {
  const apiError = toApiError(error)
  return apiError.status === 400 && (apiError.fieldErrors.token?.length ?? 0) > 0
}
