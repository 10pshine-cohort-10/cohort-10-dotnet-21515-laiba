import { z } from 'zod'

// Limits match the backend's UserConstraints and the Identity password policy.
export const NAME_MAX_LENGTH = 100
export const EMAIL_MAX_LENGTH = 256
export const PASSWORD_MIN_LENGTH = 8
export const PASSWORD_MAX_LENGTH = 128

/**
 * The emails the backend accepts: exactly one "@", neither first nor last (FluentValidation's EmailAddress and
 * Identity's own email check), using only the characters Identity allows in a username, because the email is
 * also the username: ASCII letters, digits and the symbols listed below. So `uma!tag@example.com` is valid.
 */
const EMAIL_PATTERN = /^[A-Za-z0-9._+!#$%&'*/=?^`{|}~-]+@[A-Za-z0-9._+!#$%&'*/=?^`{|}~-]+$/

export const emailSchema = z
  .string()
  .trim()
  .min(1, 'Email is required.')
  .max(EMAIL_MAX_LENGTH, `Email must be at most ${EMAIL_MAX_LENGTH} characters.`)
  // Checked only once the value is present and short enough, so an empty field shows one message.
  .pipe(z.string().regex(EMAIL_PATTERN, 'Enter a valid email address.'))

/**
 * A new password as the backend's Identity policy requires it. Identity's PasswordValidator checks ASCII only:
 * a lowercase letter is a-z, an uppercase letter A-Z, a digit 0-9, and a symbol is anything else, so a letter
 * such as é or Ü counts as a symbol, not as a letter.
 */
export const newPasswordSchema = z
  .string()
  .min(PASSWORD_MIN_LENGTH, `Password must be at least ${PASSWORD_MIN_LENGTH} characters.`)
  .max(PASSWORD_MAX_LENGTH, `Password must be at most ${PASSWORD_MAX_LENGTH} characters.`)
  .regex(/[a-z]/, 'Password must contain a lowercase letter.')
  .regex(/[A-Z]/, 'Password must contain an uppercase letter.')
  .regex(/[0-9]/, 'Password must contain a digit.')
  .regex(/[^a-zA-Z0-9]/, 'Password must contain a symbol.')

export const loginSchema = z.object({
  email: emailSchema,
  password: z
    .string()
    .min(1, 'Password is required.')
    .max(PASSWORD_MAX_LENGTH, `Password must be at most ${PASSWORD_MAX_LENGTH} characters.`),
})

export type LoginFormValues = z.infer<typeof loginSchema>

export const registerSchema = z
  .object({
    name: z
      .string()
      .trim()
      .min(1, 'Name is required.')
      .max(NAME_MAX_LENGTH, `Name must be at most ${NAME_MAX_LENGTH} characters.`),
    email: emailSchema,
    password: newPasswordSchema,
    confirmPassword: z.string().min(1, 'Confirm your password.'),
  })
  .refine((values) => values.password === values.confirmPassword, {
    message: 'Passwords do not match.',
    path: ['confirmPassword'],
  })

export type RegisterFormValues = z.infer<typeof registerSchema>

export const forgotPasswordSchema = z.object({ email: emailSchema })

export type ForgotPasswordFormValues = z.infer<typeof forgotPasswordSchema>

export const resetPasswordSchema = z
  .object({
    newPassword: newPasswordSchema,
    confirmPassword: z.string().min(1, 'Confirm your new password.'),
  })
  .refine((values) => values.newPassword === values.confirmPassword, {
    message: 'Passwords do not match.',
    path: ['confirmPassword'],
  })

export type ResetPasswordFormValues = z.infer<typeof resetPasswordSchema>
