import { isAxiosError } from 'axios'
import type { ProblemDetails } from '../types/api'

const NETWORK_ERROR_MESSAGE = 'Cannot reach the server. Check your connection and try again.'
const UNEXPECTED_ERROR_MESSAGE = 'Something went wrong. Please try again.'

/** A failed API call, normalised from the backend's ProblemDetails body. */
export class ApiError extends Error {
  /** HTTP status, or 0 when no response arrived (network failure, CORS, server down). */
  readonly status: number
  /** Validation messages keyed by camelCase field name (`Title` -> `title`). */
  readonly fieldErrors: Record<string, string[]>
  /** Validation messages that belong to no field (sent under an empty key). */
  readonly formErrors: string[]
  /** Seconds to wait before retrying, from the `Retry-After` header of a `429`. */
  readonly retryAfterSeconds: number | null
  readonly traceId: string | null

  constructor(options: {
    status: number
    message: string
    fieldErrors?: Record<string, string[]>
    formErrors?: string[]
    retryAfterSeconds?: number | null
    traceId?: string | null
  }) {
    super(options.message)
    this.name = 'ApiError'
    this.status = options.status
    this.fieldErrors = options.fieldErrors ?? {}
    this.formErrors = options.formErrors ?? []
    this.retryAfterSeconds = options.retryAfterSeconds ?? null
    this.traceId = options.traceId ?? null
  }
}

/**
 * Turns a backend validation key into the frontend field name: FluentValidation sends `AssignedToUserId`,
 * model binding sends `$.assignedToUserId`; both become `assignedToUserId`.
 */
export function toFieldName(key: string): string {
  const name = key.startsWith('$.') ? key.slice(2) : key
  return name
    .split('.')
    .map((part) => part.charAt(0).toLowerCase() + part.slice(1))
    .join('.')
}

function parseRetryAfter(value: unknown): number | null {
  if (typeof value !== 'string' && typeof value !== 'number') {
    return null
  }
  const seconds = Number(value)
  return Number.isFinite(seconds) && seconds >= 0 ? Math.ceil(seconds) : null
}

function isProblemDetails(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null
}

function retryMessage(seconds: number | null): string {
  if (seconds === null) {
    return 'Too many attempts. Please wait a moment and try again.'
  }
  return `Too many attempts. Try again in ${seconds} second${seconds === 1 ? '' : 's'}.`
}

/** Normalises anything a query or mutation can throw into an {@link ApiError}. */
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) {
    return error
  }

  if (!isAxiosError(error)) {
    return new ApiError({ status: 0, message: UNEXPECTED_ERROR_MESSAGE })
  }

  if (!error.response) {
    return new ApiError({ status: 0, message: NETWORK_ERROR_MESSAGE })
  }

  const { status, data, headers } = error.response
  const problem = isProblemDetails(data) ? data : {}

  if (status === 429) {
    const retryAfterSeconds = parseRetryAfter(headers['retry-after'])
    return new ApiError({ status, message: retryMessage(retryAfterSeconds), retryAfterSeconds })
  }

  const fieldErrors: Record<string, string[]> = {}
  const formErrors: string[] = []
  for (const [key, messages] of Object.entries(problem.errors ?? {})) {
    if (key === '') {
      formErrors.push(...messages)
    } else {
      const field = toFieldName(key)
      fieldErrors[field] = [...(fieldErrors[field] ?? []), ...messages]
    }
  }

  return new ApiError({
    status,
    message: problem.detail ?? problem.title ?? UNEXPECTED_ERROR_MESSAGE,
    fieldErrors,
    formErrors,
    traceId: problem.traceId ?? null,
  })
}
