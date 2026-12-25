import { forgotPasswordSchema, loginSchema, registerSchema } from './schemas'

function passwordErrors(password: string) {
  const result = registerSchema.safeParse({
    name: 'Uma',
    email: 'uma@example.com',
    password,
    confirmPassword: password,
  })
  return result.success ? [] : result.error.issues.map((issue) => issue.message)
}

function emailErrors(email: string) {
  const result = registerSchema.safeParse({
    name: 'Uma',
    email,
    password: 'Str0ng!Pass',
    confirmPassword: 'Str0ng!Pass',
  })
  return result.success ? [] : result.error.issues.map((issue) => issue.message)
}

describe('registerSchema password rules', () => {
  it('accepts a password the backend accepts', () => {
    expect(passwordErrors('Str0ng!Pass')).toEqual([])
  })

  it('counts only a-z and A-Z as letters, as ASP.NET Identity does', () => {
    // To Identity é and Ü are symbols, so this has no lowercase or uppercase letter.
    expect(passwordErrors('éÜ1!éééé')).toEqual([
      'Password must contain a lowercase letter.',
      'Password must contain an uppercase letter.',
    ])
  })

  it('counts a non-ASCII letter as the symbol, as ASP.NET Identity does', () => {
    expect(passwordErrors('Strong1é')).toEqual([])
  })

  it.each([
    ['STRONG1!', 'Password must contain a lowercase letter.'],
    ['strong1!', 'Password must contain an uppercase letter.'],
    ['Strong!!', 'Password must contain a digit.'],
    ['Strong12', 'Password must contain a symbol.'],
  ])('rejects %s', (password, message) => {
    expect(passwordErrors(password)).toEqual([message])
  })
})

describe('emailSchema', () => {
  it.each([
    'uma@example.com',
    'uma!tag@example.com',
    "o'neil+tasks@example.co.uk",
    'uma@localhost',
  ])('accepts %s, which the backend accepts', (email) => {
    expect(emailErrors(email)).toEqual([])
  })

  it.each([
    'uma',
    '@example.com',
    'uma@',
    'uma@@example.com',
    'uma@exa mple.com',
    'üma@example.com',
  ])('rejects %s, which the backend rejects', (email) => {
    expect(emailErrors(email)).toEqual(['Enter a valid email address.'])
  })

  it('requires a value and keeps the length limit', () => {
    expect(emailErrors('   ')).toEqual(['Email is required.'])
    expect(emailErrors(`${'a'.repeat(245)}@example.com`)).toEqual([
      'Email must be at most 256 characters.',
    ])
  })

  it('is the same rule for sign-in and password recovery', () => {
    const credentials = { email: ' uma!tag@example.com ', password: 'anything' }

    expect(loginSchema.parse(credentials).email).toBe('uma!tag@example.com')
    expect(forgotPasswordSchema.safeParse({ email: 'uma!tag@example.com' }).success).toBe(true)
    expect(loginSchema.safeParse({ ...credentials, email: 'not-an-email' }).success).toBe(false)
  })
})
