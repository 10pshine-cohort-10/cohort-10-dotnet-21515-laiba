import { fireEvent, screen } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { ok } from '../test/mockApi'
import { renderWithProviders } from '../test/renderWithProviders'
import { ForgotPasswordPage } from './ForgotPasswordPage'

function renderPage() {
  return renderWithProviders(<ForgotPasswordPage />, { user: null, path: '/forgot-password' })
}

function submit(email: string) {
  fireEvent.change(screen.getByLabelText('Email'), { target: { value: email } })
  fireEvent.click(screen.getByRole('button', { name: 'Send reset link' }))
}

describe('ForgotPasswordPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('validates the email before sending anything', async () => {
    const post = vi.spyOn(apiClient, 'post')
    renderPage()

    submit('not-an-email')

    expect(await screen.findByText('Enter a valid email address.')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()
  })

  it('shows the same generic confirmation whether or not the account exists', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(undefined))
    renderPage()

    submit(' someone@example.com ')

    expect(await screen.findByRole('heading', { name: 'Check your email' })).toBeInTheDocument()
    expect(screen.getByText(/If an account exists for/)).toBeInTheDocument()
    expect(post).toHaveBeenCalledWith('/api/auth/forgot-password', { email: 'someone@example.com' })
  })

  it('explains when too many requests were made', async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({ status: 429, message: 'Too many attempts. Try again in 60 seconds.' }),
    )
    renderPage()

    submit('someone@example.com')

    expect(
      await screen.findByText('Too many attempts. Try again in 60 seconds.'),
    ).toBeInTheDocument()
  })

  it('links back to sign in', () => {
    renderPage()

    expect(screen.getByRole('link', { name: 'Back to sign in' })).toHaveAttribute('href', '/login')
  })
})
