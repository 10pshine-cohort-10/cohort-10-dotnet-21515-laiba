import { act, fireEvent, screen } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { ok } from '../test/mockApi'
import { normalUser, renderWithProviders } from '../test/renderWithProviders'
import { ConfirmEmailPage } from './ConfirmEmailPage'

const LINK = `/confirm-email#userId=${normalUser.id}&email=${encodeURIComponent('uma+new@example.com')}&token=abc`

function renderPage(options: Parameters<typeof renderWithProviders>[1] = {}) {
  return renderWithProviders(<ConfirmEmailPage />, {
    user: null,
    path: '/confirm-email',
    initialEntry: LINK,
    ...options,
  })
}

describe('ConfirmEmailPage', () => {
  afterEach(() => vi.restoreAllMocks())

  it('changes nothing until the user confirms', () => {
    const post = vi.spyOn(apiClient, 'post')
    renderPage()

    expect(screen.getByText('uma+new@example.com')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()
  })

  it('confirms the new email and signs a signed-in tab out', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(undefined))
    const logout = vi.fn()
    renderPage({ user: normalUser, auth: { logout } })

    fireEvent.click(screen.getByRole('button', { name: 'Confirm email' }))

    expect(
      await screen.findByRole('heading', { name: 'Your email has been changed' }),
    ).toBeInTheDocument()
    expect(post).toHaveBeenCalledWith('/api/auth/confirm-email-change', {
      userId: normalUser.id,
      newEmail: 'uma+new@example.com',
      token: 'abc',
    })
    expect(logout).toHaveBeenCalledTimes(1)
  })

  it('shows the invalid-link state for a used or expired link', async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: { token: ['This link is invalid or has expired. Request a new one.'] },
      }),
    )
    renderPage()

    fireEvent.click(screen.getByRole('button', { name: 'Confirm email' }))

    expect(
      await screen.findByRole('heading', { name: "This confirmation link doesn't work" }),
    ).toBeInTheDocument()
  })

  it('shows a conflict without leaving the page when the email was taken meanwhile', async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({ status: 409, message: 'An account with this email already exists.' }),
    )
    renderPage()

    fireEvent.click(screen.getByRole('button', { name: 'Confirm email' }))

    expect(
      await screen.findByText('An account with this email already exists.'),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Confirm email' })).toBeInTheDocument()
  })

  it('explains that an incomplete link does not work', () => {
    renderPage({ initialEntry: '/confirm-email#userId=x' })

    expect(
      screen.getByRole('heading', { name: "This confirmation link doesn't work" }),
    ).toBeInTheDocument()
  })

  it('reads a complete link pasted into the same tab after an incomplete one', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(undefined))
    const { router } = renderPage({
      initialEntry: `/confirm-email#userId=${normalUser.id}&token=abc`,
    })
    expect(
      screen.getByRole('heading', { name: "This confirmation link doesn't work" }),
    ).toBeInTheDocument()

    await act(() => router.navigate(LINK))

    expect(screen.getByText('uma+new@example.com')).toBeInTheDocument()
    expect(router.state.location.hash).toBe('')
    fireEvent.click(screen.getByRole('button', { name: 'Confirm email' }))
    await screen.findByRole('heading', { name: 'Your email has been changed' })
    expect(post).toHaveBeenCalledWith('/api/auth/confirm-email-change', {
      userId: normalUser.id,
      newEmail: 'uma+new@example.com',
      token: 'abc',
    })
  })
})
