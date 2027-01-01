import { fireEvent, render, screen } from '@testing-library/react'
import { ApiError } from '../../api/errors'
import { RegisterForm } from './RegisterForm'

const LABELS = ['Full name*', 'Email*', 'Password*', 'Confirm password*'] as const

function fill(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

function fillValidForm() {
  fill('Full name*', 'Uma User')
  fill('Email*', 'uma!tag@example.com')
  fill('Password*', 'Str0ng!Pass')
  fill('Confirm password*', 'Str0ng!Pass')
}

const duplicateEmail = () =>
  new ApiError({ status: 409, message: 'An account with this email already exists.' })

describe('RegisterForm', () => {
  it('marks all four fields required, keeping its own validation messages', async () => {
    const onSubmit = vi.fn()
    render(<RegisterForm onSubmit={onSubmit} />)

    for (const label of LABELS) {
      expect(screen.getByLabelText(label)).toBeRequired()
    }
    fireEvent.click(screen.getByRole('button', { name: 'Create account' }))

    expect(await screen.findByText('Name is required.')).toBeInTheDocument()
    expect(screen.getByText('Confirm your password.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits the name, email and password, without the confirmation', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined)
    render(<RegisterForm onSubmit={onSubmit} />)

    fillValidForm()
    fireEvent.click(screen.getByRole('button', { name: 'Create account' }))

    await vi.waitFor(() =>
      expect(onSubmit).toHaveBeenCalledWith({
        name: 'Uma User',
        email: 'uma!tag@example.com',
        password: 'Str0ng!Pass',
      }),
    )
  })

  it.each(LABELS)("clears the last attempt's message when %s is edited", async (label) => {
    render(<RegisterForm onSubmit={vi.fn().mockRejectedValue(duplicateEmail())} />)
    fillValidForm()
    fireEvent.click(screen.getByRole('button', { name: 'Create account' }))
    await screen.findByText('An account with this email already exists.')

    fill(label, 'Changed1!')

    expect(screen.queryByText('An account with this email already exists.')).not.toBeInTheDocument()
  })

  it("clears the last attempt's message when a new attempt fails validation", async () => {
    const onSubmit = vi.fn().mockRejectedValue(duplicateEmail())
    render(<RegisterForm onSubmit={onSubmit} />)
    fillValidForm()
    fireEvent.click(screen.getByRole('button', { name: 'Create account' }))
    await screen.findByText('An account with this email already exists.')
    // The value changes without an input event; the form only learns of it on blur.
    const name = screen.getByLabelText<HTMLInputElement>('Full name*')
    name.value = ''
    fireEvent.blur(name)

    fireEvent.click(screen.getByRole('button', { name: 'Create account' }))

    expect(await screen.findByText('Name is required.')).toBeInTheDocument()
    expect(screen.queryByText('An account with this email already exists.')).not.toBeInTheDocument()
    expect(onSubmit).toHaveBeenCalledOnce()
  })
})
