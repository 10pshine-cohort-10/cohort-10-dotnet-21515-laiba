import { registerSchema } from './schemas'

function passwordErrors(password: string) {
  const result = registerSchema.safeParse({
    name: 'Uma',
    email: 'uma@example.com',
    password,
    confirmPassword: password,
  })
  return result.success ? [] : result.error.issues.map((issue) => issue.message)
}

describe('registerSchema password rules', () => {
  it('accepts a password the backend accepts', () => {
    expect(passwordErrors('Str0ng!Pass')).toEqual([])
  })

  it('accepts letters outside A-Z, as ASP.NET Identity does', () => {
    // é and Ü are a lowercase and an uppercase letter to Identity; "!" is the symbol.
    expect(passwordErrors('éÜ1!éééé')).toEqual([])
  })

  it('does not count a non-ASCII letter as a symbol', () => {
    expect(passwordErrors('Strong1é')).toEqual(['Password must contain a symbol.'])
  })

  it.each([
    ['STRONG1!', 'Password must contain a lowercase letter.'],
    ['strong1!', 'Password must contain an uppercase letter.'],
    ['Strong!!', 'Password must contain a digit.'],
  ])('rejects %s', (password, message) => {
    expect(passwordErrors(password)).toEqual([message])
  })
})
