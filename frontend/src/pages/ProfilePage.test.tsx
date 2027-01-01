import { fireEvent, screen, within } from '@testing-library/react'
import { apiClient } from '../api/client'
import { ApiError } from '../api/errors'
import { ok } from '../test/mockApi'
import { adminUser, normalUser, renderWithProviders } from '../test/renderWithProviders'
import type { Profile } from '../types/profile'
import { ProfilePage } from './ProfilePage'

const umaProfile: Profile = {
  ...normalUser,
  bio: 'Keeps the release notes tidy.',
  phoneNumber: null,
  avatarUrl: null,
  createdAtUtc: '2026-03-04T10:00:00Z',
}

function mockProfile(profile: Profile = umaProfile) {
  return vi.spyOn(apiClient, 'get').mockImplementation(async (url) => {
    if (url === '/api/profile') {
      return ok(profile)
    }
    throw new Error(`Unexpected GET ${url}`)
  })
}

function renderProfile(options: Parameters<typeof renderWithProviders>[1] = {}) {
  return renderWithProviders(<ProfilePage />, { user: normalUser, path: '/profile', ...options })
}

function region(name: string) {
  return screen.getByRole('region', { name })
}

function fill(label: string, value: string, container: HTMLElement = document.body) {
  // Exact, so "New password" does not also match "Confirm new password"; required labels end in "*".
  const field =
    within(container).queryByLabelText(label) ?? within(container).getByLabelText(`${label}*`)
  fireEvent.change(field, { target: { value } })
}

function chooseFile(file: File) {
  fireEvent.change(screen.getByLabelText('Choose a profile picture'), { target: { files: [file] } })
}

describe('ProfilePage', () => {
  beforeEach(() => {
    URL.createObjectURL = vi.fn(() => 'blob:preview')
    URL.revokeObjectURL = vi.fn()
  })
  afterEach(() => vi.restoreAllMocks())

  it('shows a loading state, then the profile with its account details', async () => {
    mockProfile()
    renderProfile()

    expect(screen.getByLabelText('Loading your profile')).toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: normalUser.name })).toBeInTheDocument()
    const account = region('Account')
    expect(within(account).getByText(normalUser.email)).toBeInTheDocument()
    expect(within(account).getByText('Only an Admin can change your role.')).toBeInTheDocument()
    expect(screen.getByLabelText('Short bio')).toHaveValue(umaProfile.bio)
    expect(screen.getByText('Update the status of your tasks')).toBeInTheDocument()
    expect(screen.queryByText(/Create tasks and assign them/)).not.toBeInTheDocument()
  })

  it('lists the Admin permissions for an Admin', async () => {
    mockProfile({ ...umaProfile, ...adminUser })
    renderProfile({ user: adminUser, path: '/admin/profile' })

    expect(
      await screen.findByText('Create tasks and assign them to team members'),
    ).toBeInTheDocument()
  })

  it('shows an error state with a retry when the profile cannot be loaded', async () => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(
      new ApiError({ status: 0, message: 'Server down.' }),
    )
    renderProfile()

    expect(await screen.findByText('Your profile could not be loaded')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /try again/i })).toBeInTheDocument()
  })

  it('saves edited personal information and never sends a role or email', async () => {
    mockProfile()
    const saved = { ...umaProfile, name: 'Uma Updated', phoneNumber: '+44 20 7946 0958' }
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue(ok(saved))
    renderProfile()
    const personal = await screen.findByRole('region', { name: 'Personal information' })
    const save = within(personal).getByRole('button', { name: 'Save changes' })
    expect(save).toBeDisabled()

    fill('Full name', '  Uma Updated ', personal)
    fill('Contact number', '+44 20 7946 0958', personal)
    fireEvent.click(save)

    expect(await screen.findByText('Profile saved.')).toBeInTheDocument()
    expect(put).toHaveBeenCalledWith('/api/profile', {
      name: 'Uma Updated',
      bio: umaProfile.bio,
      phoneNumber: '+44 20 7946 0958',
    })
  })

  it('restores the saved values on cancel', async () => {
    mockProfile()
    renderProfile()
    const personal = await screen.findByRole('region', { name: 'Personal information' })

    fill('Full name', 'Someone else', personal)
    fireEvent.click(within(personal).getByRole('button', { name: 'Cancel' }))

    expect(within(personal).getByLabelText('Full name*')).toHaveValue(normalUser.name)
  })

  it('validates the phone number and the name before saving', async () => {
    mockProfile()
    const put = vi.spyOn(apiClient, 'put')
    renderProfile()
    const personal = await screen.findByRole('region', { name: 'Personal information' })

    fill('Full name', ' ', personal)
    fill('Contact number', 'call me', personal)
    fireEvent.click(within(personal).getByRole('button', { name: 'Save changes' }))

    expect(await within(personal).findByText('Name is required.')).toBeInTheDocument()
    expect(within(personal).getByText(/Enter a phone number/)).toBeInTheDocument()
    expect(put).not.toHaveBeenCalled()
  })

  it('shows server validation errors beside their fields', async () => {
    mockProfile()
    vi.spyOn(apiClient, 'put').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: { bio: ['Bio is too long.'] },
      }),
    )
    renderProfile()
    const personal = await screen.findByRole('region', { name: 'Personal information' })

    fill('Short bio', 'Something new', personal)
    fireEvent.click(within(personal).getByRole('button', { name: 'Save changes' }))

    expect(await within(personal).findByText('Bio is too long.')).toBeInTheDocument()
  })

  it('rejects a file that is not a PNG, JPEG or WebP image without uploading it', async () => {
    mockProfile()
    const put = vi.spyOn(apiClient, 'put')
    renderProfile()
    await screen.findByRole('button', { name: 'Upload picture' })

    chooseFile(new File(['<svg/>'], 'avatar.svg', { type: 'image/svg+xml' }))

    expect(await screen.findByText('Choose a PNG, JPEG or WebP image.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save picture' })).not.toBeInTheDocument()
    expect(put).not.toHaveBeenCalled()
  })

  it('rejects a picture larger than 2 MB', async () => {
    mockProfile()
    renderProfile()
    await screen.findByRole('button', { name: 'Upload picture' })

    chooseFile(new File([new Uint8Array(2 * 1024 * 1024 + 1)], 'big.png', { type: 'image/png' }))

    expect(await screen.findByText('The picture must be 2 MB or smaller.')).toBeInTheDocument()
  })

  it('previews a chosen picture and uploads it only when saved', async () => {
    mockProfile()
    const saved = { ...umaProfile, avatarUrl: '/api/avatars/0123456789abcdef0123456789abcdef.png' }
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue(ok(saved))
    renderProfile()
    await screen.findByRole('button', { name: 'Upload picture' })
    const file = new File(['png'], 'me.png', { type: 'image/png' })

    chooseFile(file)

    expect(await screen.findByText('Preview of your new picture')).toBeInTheDocument()
    expect(document.querySelector('img')).toHaveAttribute('src', 'blob:preview')
    expect(put).not.toHaveBeenCalled()

    fireEvent.click(screen.getByRole('button', { name: 'Save picture' }))

    expect(await screen.findByText('Profile picture updated.')).toBeInTheDocument()
    const [url, body, config] = put.mock.calls[0]
    expect(url).toBe('/api/profile/avatar')
    expect((body as FormData).get('file')).toBe(file)
    expect(config).toEqual({ headers: { 'Content-Type': 'multipart/form-data' } })
  })

  it('cancels a preview without uploading', async () => {
    mockProfile()
    const put = vi.spyOn(apiClient, 'put')
    renderProfile()
    await screen.findByRole('button', { name: 'Upload picture' })

    chooseFile(new File(['png'], 'me.png', { type: 'image/png' }))
    const save = await screen.findByRole('button', { name: 'Save picture' })
    fireEvent.click(within(save.parentElement!).getByRole('button', { name: 'Cancel' }))

    expect(screen.getByRole('button', { name: 'Upload picture' })).toBeInTheDocument()
    expect(put).not.toHaveBeenCalled()
    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:preview')
  })

  it("shows the server's reason when it rejects an uploaded picture", async () => {
    mockProfile()
    vi.spyOn(apiClient, 'put').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: { file: ['The picture must be between 64 and 4096 pixels wide and tall.'] },
      }),
    )
    renderProfile()
    await screen.findByRole('button', { name: 'Upload picture' })

    chooseFile(new File(['png'], 'tiny.png', { type: 'image/png' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Save picture' }))

    expect(await screen.findByText(/between 64 and 4096 pixels/)).toBeInTheDocument()
  })

  it('removes the picture after confirmation', async () => {
    mockProfile({ ...umaProfile, avatarUrl: '/api/avatars/0123456789abcdef0123456789abcdef.png' })
    const remove = vi.spyOn(apiClient, 'delete').mockResolvedValue(ok(umaProfile))
    renderProfile()

    fireEvent.click(await screen.findByRole('button', { name: 'Remove' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Remove picture' }))

    expect(await screen.findByText('Profile picture removed.')).toBeInTheDocument()
    expect(remove).toHaveBeenCalledWith('/api/profile/avatar')
  })

  it('changes the password and keeps this session with the returned token', async () => {
    mockProfile()
    const token = { accessToken: 'new', tokenType: 'Bearer', expiresAtUtc: '2999-01-01T00:00:00Z' }
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(token))
    const renewSession = vi.fn()
    renderProfile({ auth: { renewSession } })
    const password = await screen.findByRole('region', { name: 'Password' })

    fill('Current password', 'Str0ng!Pass', password)
    fill('New password', 'N3w!Password', password)
    fill('Confirm new password', 'N3w!Password', password)
    fireEvent.click(within(password).getByRole('button', { name: 'Change password' }))

    expect(await screen.findByText(/Password changed/)).toBeInTheDocument()
    expect(post).toHaveBeenCalledWith('/api/profile/password', {
      currentPassword: 'Str0ng!Pass',
      newPassword: 'N3w!Password',
    })
    expect(renewSession).toHaveBeenCalledWith(token)
    expect(within(password).getByLabelText('Current password')).toHaveValue('')
  })

  it('checks the new password before sending it', async () => {
    mockProfile()
    const post = vi.spyOn(apiClient, 'post')
    renderProfile()
    const password = await screen.findByRole('region', { name: 'Password' })

    fill('Current password', 'Str0ng!Pass', password)
    fill('New password', 'weakpass', password)
    fill('Confirm new password', 'different', password)
    fireEvent.click(within(password).getByRole('button', { name: 'Change password' }))

    expect(
      await within(password).findByText('Password must contain an uppercase letter.'),
    ).toBeInTheDocument()
    expect(within(password).getByText('Passwords do not match.')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()
  })

  it('shows a wrong current password beside that field', async () => {
    mockProfile()
    vi.spyOn(apiClient, 'post').mockRejectedValue(
      new ApiError({
        status: 400,
        message: 'One or more validation errors occurred.',
        fieldErrors: { currentPassword: ['The current password is incorrect.'] },
      }),
    )
    renderProfile()
    const password = await screen.findByRole('region', { name: 'Password' })

    fill('Current password', 'Wr0ng!Pass', password)
    fill('New password', 'N3w!Password', password)
    fill('Confirm new password', 'N3w!Password', password)
    fireEvent.click(within(password).getByRole('button', { name: 'Change password' }))

    expect(
      await within(password).findByText('The current password is incorrect.'),
    ).toBeInTheDocument()
  })

  it('requests an email change and explains that the sign-in email changes only after confirmation', async () => {
    mockProfile()
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue(ok(undefined))
    renderProfile()
    const account = await screen.findByRole('region', { name: 'Account' })

    fireEvent.click(within(account).getByRole('button', { name: 'Change email' }))
    fill('New email', 'uma.new@example.com', account)
    fill('Current password', 'Str0ng!Pass', account)
    fireEvent.click(within(account).getByRole('button', { name: 'Send confirmation link' }))

    expect(await within(account).findByText(/We sent a confirmation link to/)).toBeInTheDocument()
    expect(post).toHaveBeenCalledWith('/api/profile/email', {
      newEmail: 'uma.new@example.com',
      currentPassword: 'Str0ng!Pass',
    })
    expect(within(account).getAllByText(normalUser.email).length).toBeGreaterThan(0)
  })
})
