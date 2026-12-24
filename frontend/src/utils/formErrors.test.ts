import { ApiError } from '../api/errors'
import { applyServerErrors } from './formErrors'

interface Fields {
  title: string
  categoryId: string
}

describe('applyServerErrors', () => {
  it('sets known fields and returns the rest for the form', () => {
    const setError = vi.fn()
    const error = new ApiError({
      status: 400,
      message: 'One or more validation errors occurred.',
      fieldErrors: { title: ['Too long.'], dueDate: ['In the past.'] },
      formErrors: ['General problem.'],
    })

    const formMessages = applyServerErrors<Fields>(error, setError, ['title', 'categoryId'])

    expect(setError).toHaveBeenCalledWith(
      'title',
      { type: 'server', message: 'Too long.' },
      { shouldFocus: true },
    )
    expect(formMessages).toEqual(['General problem.', 'In the past.'])
  })

  it('returns no form messages when every message was shown at a field', () => {
    const setError = vi.fn()
    const error = new ApiError({
      status: 400,
      message: 'Validation failed.',
      fieldErrors: { title: ['Required.'] },
    })

    expect(applyServerErrors<Fields>(error, setError, ['title'])).toEqual([])
  })

  it('returns the error message when there are no field errors', () => {
    const error = new ApiError({ status: 401, message: 'Invalid email or password.' })

    expect(applyServerErrors<Fields>(error, vi.fn(), ['title'])).toEqual([
      'Invalid email or password.',
    ])
  })
})
