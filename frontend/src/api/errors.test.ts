import { AxiosError, AxiosHeaders, type InternalAxiosRequestConfig } from 'axios'
import { ApiError, toApiError, toFieldName } from './errors'

function axiosErrorWith(
  status: number,
  data: unknown,
  headers: Record<string, string> = {},
): AxiosError {
  const config = { headers: new AxiosHeaders() } as InternalAxiosRequestConfig
  return new AxiosError('Request failed', 'ERR_BAD_REQUEST', config, null, {
    status,
    statusText: '',
    data,
    headers,
    config,
  })
}

describe('toFieldName', () => {
  it.each([
    ['Title', 'title'],
    ['AssignedToUserId', 'assignedToUserId'],
    ['$.dueDate', 'dueDate'],
    ['Items.Name', 'items.name'],
  ])('converts %s to %s', (key, expected) => {
    expect(toFieldName(key)).toBe(expected)
  })
})

describe('toApiError', () => {
  it('maps validation errors to camelCase fields and keeps empty-key messages for the form', () => {
    const error = toApiError(
      axiosErrorWith(400, {
        status: 400,
        detail: 'One or more validation errors occurred.',
        traceId: 'trace-1',
        errors: { Title: ["'Title' must not be empty."], '': ['Passwords must have a digit.'] },
      }),
    )

    expect(error).toBeInstanceOf(ApiError)
    expect(error.status).toBe(400)
    expect(error.fieldErrors).toEqual({ title: ["'Title' must not be empty."] })
    expect(error.formErrors).toEqual(['Passwords must have a digit.'])
    expect(error.traceId).toBe('trace-1')
  })

  it('uses the ProblemDetails detail as the message', () => {
    const error = toApiError(
      axiosErrorWith(409, { status: 409, detail: 'An account with this email already exists.' }),
    )

    expect(error.status).toBe(409)
    expect(error.message).toBe('An account with this email already exists.')
  })

  it('reads Retry-After from a 429', () => {
    const error = toApiError(axiosErrorWith(429, '', { 'retry-after': '42' }))

    expect(error.status).toBe(429)
    expect(error.retryAfterSeconds).toBe(42)
    expect(error.message).toBe('Too many attempts. Try again in 42 seconds.')
  })

  it('handles a 429 without Retry-After', () => {
    const error = toApiError(axiosErrorWith(429, ''))

    expect(error.retryAfterSeconds).toBeNull()
    expect(error.message).toMatch(/wait a moment/)
  })

  it('reports a network failure as status 0', () => {
    const error = toApiError(new AxiosError('Network Error', 'ERR_NETWORK'))

    expect(error.status).toBe(0)
    expect(error.message).toMatch(/Cannot reach the server/)
  })

  it('falls back to a generic message for a non-ProblemDetails body', () => {
    const error = toApiError(axiosErrorWith(500, 'oops'))

    expect(error.status).toBe(500)
    expect(error.message).toBe('Something went wrong. Please try again.')
  })

  it('returns an existing ApiError unchanged', () => {
    const original = new ApiError({ status: 404, message: 'Not found' })

    expect(toApiError(original)).toBe(original)
  })
})
