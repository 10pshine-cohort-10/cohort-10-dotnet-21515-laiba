import { fireEvent, render, screen } from '@testing-library/react'
import { ApiError } from '../../api/errors'
import { LoginForm } from './LoginForm'

function fill(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

describe('LoginForm', () => {
  it('shows validation errors and does not submit an empty form', async () => {
    const onSubmit = vi.fn()
    render(<LoginForm onSubmit={onSubmit} />)

    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByText('Email is required.')).toBeInTheDocument()
    expect(screen.getByText('Password is required.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits trimmed credentials', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined)
    render(<LoginForm onSubmit={onSubmit} />)

    fill('Email', '  jane@example.com ')
    fill('Password', 'Str0ng!Pass')
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    await vi.waitFor(() =>
      expect(onSubmit).toHaveBeenCalledWith({ email: 'jane@example.com', password: 'Str0ng!Pass' }),
    )
  })

  it('shows the server message when the credentials are rejected', async () => {
    const onSubmit = vi
      .fn()
      .mockRejectedValue(new ApiError({ status: 401, message: 'Invalid email or password.' }))
    render(<LoginForm onSubmit={onSubmit} />)

    fill('Email', 'jane@example.com')
    fill('Password', 'wrong-password')
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password.')
  })

  it('shows the wait time when rate limited', async () => {
    const onSubmit = vi.fn().mockRejectedValue(
      new ApiError({
        status: 429,
        message: 'Too many attempts. Try again in 30 seconds.',
        retryAfterSeconds: 30,
      }),
    )
    render(<LoginForm onSubmit={onSubmit} />)

    fill('Email', 'jane@example.com')
    fill('Password', 'Str0ng!Pass')
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Try again in 30 seconds.')
  })
})
