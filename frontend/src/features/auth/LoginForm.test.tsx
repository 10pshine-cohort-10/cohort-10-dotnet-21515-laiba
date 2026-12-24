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

    fill('Email*', '  jane@example.com ')
    fill('Password*', 'Str0ng!Pass')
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

    fill('Email*', 'jane@example.com')
    fill('Password*', 'wrong-password')
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password.')
  })

  it('marks both fields required, keeping its own validation messages', () => {
    render(<LoginForm onSubmit={vi.fn()} />)

    expect(screen.getByLabelText('Email*')).toBeRequired()
    expect(screen.getByLabelText('Password*')).toBeRequired()
    expect(screen.getByRole('button', { name: 'Sign in' }).closest('form')).toHaveAttribute(
      'novalidate',
    )
  })

  it.each(['Email*', 'Password*'])(
    "clears the last attempt's message when %s is edited",
    async (label) => {
      const onSubmit = vi
        .fn()
        .mockRejectedValue(new ApiError({ status: 401, message: 'Invalid email or password.' }))
      render(<LoginForm onSubmit={onSubmit} />)
      fill('Email*', 'jane@example.com')
      fill('Password*', 'wrong-password')
      fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
      await screen.findByText('Invalid email or password.')

      fill(label, 'something-else@example.com')

      expect(screen.queryByText('Invalid email or password.')).not.toBeInTheDocument()
    },
  )

  it("clears the last attempt's message when a new attempt fails validation", async () => {
    const onSubmit = vi
      .fn()
      .mockRejectedValue(new ApiError({ status: 401, message: 'Invalid email or password.' }))
    render(<LoginForm onSubmit={onSubmit} />)
    fill('Email*', 'jane@example.com')
    fill('Password*', 'wrong-password')
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    await screen.findByText('Invalid email or password.')
    // The value changes without an input event (as some autofill does); the form only learns of it on blur, so
    // the message is still shown when the next attempt starts.
    const email = screen.getByLabelText<HTMLInputElement>('Email*')
    email.value = ''
    fireEvent.blur(email)
    expect(screen.getByText('Invalid email or password.')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByText('Email is required.')).toBeInTheDocument()
    expect(screen.queryByText('Invalid email or password.')).not.toBeInTheDocument()
    expect(onSubmit).toHaveBeenCalledOnce()
  })

  it('clears a server field error once that field is edited', async () => {
    const onSubmit = vi.fn().mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: { email: ['Email is not allowed.'] },
      }),
    )
    render(<LoginForm onSubmit={onSubmit} />)
    fill('Email*', 'jane@example.com')
    fill('Password*', 'Str0ng!Pass')
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    await screen.findByText('Email is not allowed.')

    fill('Email*', 'june@example.com')

    await vi.waitFor(() =>
      expect(screen.queryByText('Email is not allowed.')).not.toBeInTheDocument(),
    )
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

    fill('Email*', 'jane@example.com')
    fill('Password*', 'Str0ng!Pass')
    fireEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Try again in 30 seconds.')
  })
})
