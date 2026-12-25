import { avatarFileError } from './avatarFile'
import { changePasswordSchema, profileSchema } from './schemas'

describe('profileSchema', () => {
  it.each(['', '+44 20 7946 0958', '(020) 7946-0958'])('accepts the phone number "%s"', (phone) => {
    expect(profileSchema.safeParse({ name: 'Uma', bio: '', phoneNumber: phone }).success).toBe(true)
  })

  it('accepts a phone number of the backend maximum, 32 characters, with or without a +', () => {
    for (const phone of ['1'.repeat(32), `+${'1'.repeat(31)}`]) {
      expect(profileSchema.safeParse({ name: 'Uma', bio: '', phoneNumber: phone }).success).toBe(
        true,
      )
    }
  })

  it('rejects a phone number longer than 32 characters, with or without a +', () => {
    for (const phone of ['1'.repeat(33), `+${'1'.repeat(32)}`]) {
      expect(profileSchema.safeParse({ name: 'Uma', bio: '', phoneNumber: phone }).success).toBe(
        false,
      )
    }
  })

  it.each(['12345', 'call me', '++4420794609'])('rejects the phone number "%s"', (phone) => {
    expect(profileSchema.safeParse({ name: 'Uma', bio: '', phoneNumber: phone }).success).toBe(
      false,
    )
  })

  it('rejects a bio over 500 characters', () => {
    expect(
      profileSchema.safeParse({ name: 'Uma', bio: 'a'.repeat(501), phoneNumber: '' }).success,
    ).toBe(false)
  })
})

describe('changePasswordSchema', () => {
  it('rejects reusing the current password', () => {
    const result = changePasswordSchema.safeParse({
      currentPassword: 'Str0ng!Pass',
      newPassword: 'Str0ng!Pass',
      confirmPassword: 'Str0ng!Pass',
    })

    expect(result.success).toBe(false)
  })
})

describe('avatarFileError', () => {
  it.each([
    ['image/png', 10, null],
    ['image/jpeg', 10, null],
    ['image/webp', 10, null],
    ['image/gif', 10, 'Choose a PNG, JPEG or WebP image.'],
    ['image/svg+xml', 10, 'Choose a PNG, JPEG or WebP image.'],
    ['image/png', 2 * 1024 * 1024 + 1, 'The picture must be 2 MB or smaller.'],
  ])('a %s file of %i bytes gives %s', (type, size, expected) => {
    const file = new File([new Uint8Array(size)], 'picture', { type })

    expect(avatarFileError(file)).toBe(expected)
  })
})
