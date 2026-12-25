import { act, fireEvent, screen } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { ok } from '../test/mockApi'
import { renderWithProviders } from '../test/renderWithProviders'
import { ResetPasswordPage } from './ResetPasswordPage'

const USER_ID = 'b0000000-0000-4000-8000-000000000002'
const TOKEN = 'CfDJ8+token/with=symbols'
const LINK = `/reset-password#userId=${USER_ID}&token=${encodeURIComponent(TOKEN)}`

function renderPage(initialEntry = LINK) {
  return renderWithProviders(<ResetPasswordPage />, {
    user: null,
    path: '/reset-password',
    initialEntry,
  })
}

function submit(password: string, confirm = password) {
  fireEvent.change(screen.getByLabelText('New password'), { target: { value: password } })
  fireEvent.change(screen.getByLabelText('Confirm new password'), { target: { value: confirm } })
  fireEvent.click(screen.getByRole('button', { name: 'Set new password' }))
}

describe('ResetPasswordPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('explains that an incomplete link does not work', () => {
    renderPage('/reset-password')

    expect(
      screen.getByRole('heading', { name: "This reset link doesn't work" }),
    ).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Request a new link' })).toHaveAttribute(
      'href',
      '/forgot-password',
    )
  })

  it('removes the token from the address bar once read', async () => {
    const { router } = renderPage()

    await vi.waitFor(() => expect(router.state.location.hash).toBe(''))
    expect(screen.getByRole('heading', { name: 'Choose a new password' })).toBeInTheDocument()
  })

  it('validates the password and its confirmation before sending', async () => {
    const post = vi.spyOn(apiClient, 'post')
    renderPage()

    submit('alllowercase1!', 'something else')

    expect(
      await screen.findByText('Password must contain an uppercase letter.'),
    ).toBeInTheDocument()
    expect(screen.getByText('Passwords do not match.')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()
  })

  it('sets the new password with the decoded link values and links to sign in', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(undefined))
    renderPage()

    submit('N3w!Password')

    expect(
      await screen.findByRole('heading', { name: 'Your password has been changed' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Sign in' })).toHaveAttribute('href', '/login')
    expect(post).toHaveBeenCalledWith('/api/auth/reset-password', {
      userId: USER_ID,
      token: TOKEN,
      newPassword: 'N3w!Password',
    })
  })

  it('shows the expired-link state when the backend rejects the token', async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: { token: ['This link is invalid or has expired. Request a new one.'] },
      }),
    )
    renderPage()

    submit('N3w!Password')

    expect(
      await screen.findByRole('heading', { name: "This reset link doesn't work" }),
    ).toBeInTheDocument()
  })

  it("keeps the form and shows the policy's message for a rejected password", async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: {
          newPassword: ['Passwords must have at least one non alphanumeric character.'],
        },
      }),
    )
    renderPage()

    submit('N3w!Password')

    expect(await screen.findByText(/at least one non alphanumeric/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Set new password' })).toBeInTheDocument()
  })

  it('reads a complete link pasted into the same tab after an incomplete one', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(undefined))
    const { router } = renderPage(`/reset-password#userId=${USER_ID}`)
    expect(
      screen.getByRole('heading', { name: "This reset link doesn't work" }),
    ).toBeInTheDocument()

    await act(() => router.navigate(LINK))

    expect(screen.getByRole('heading', { name: 'Choose a new password' })).toBeInTheDocument()
    // The fragment is still removed from the address bar once read.
    expect(router.state.location.hash).toBe('')
    submit('N3w!Password')
    await screen.findByRole('heading', { name: 'Your password has been changed' })
    expect(post).toHaveBeenCalledWith('/api/auth/reset-password', {
      userId: USER_ID,
      token: TOKEN,
      newPassword: 'N3w!Password',
    })
  })

  it('starts afresh for a new link after the previous one was rejected', async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'Invalid token.',
        fieldErrors: { token: ['Invalid token.'] },
      }),
    )
    const { router } = renderPage()
    submit('N3w!Password')
    await screen.findByRole('heading', { name: "This reset link doesn't work" })

    await act(() => router.navigate(`/reset-password#userId=${USER_ID}&token=fresh`))

    expect(screen.getByRole('heading', { name: 'Choose a new password' })).toBeInTheDocument()
  })
})
