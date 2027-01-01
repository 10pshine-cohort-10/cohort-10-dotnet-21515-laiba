import { z } from 'zod'
import { emailSchema, NAME_MAX_LENGTH, newPasswordSchema } from '../auth/schemas'

// Limits and pattern match the backend's UserConstraints and UpdateProfileRequestValidator.
export const BIO_MAX_LENGTH = 500
export const PHONE_NUMBER_MAX_LENGTH = 32
// Checked together with the length, as the backend does: the pattern alone would allow 33 characters with a +.
const PHONE_PATTERN = /^\+?[0-9(][0-9 ()\-.]{6,31}$/

export const profileSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, 'Name is required.')
    .max(NAME_MAX_LENGTH, `Name must be at most ${NAME_MAX_LENGTH} characters.`),
  bio: z.string().trim().max(BIO_MAX_LENGTH, `Bio must be at most ${BIO_MAX_LENGTH} characters.`),
  phoneNumber: z
    .string()
    .trim()
    .refine(
      (value) =>
        value === '' || (value.length <= PHONE_NUMBER_MAX_LENGTH && PHONE_PATTERN.test(value)),
      'Enter a phone number with 7 to 32 digits, spaces, dashes or brackets, optionally starting with +.',
    ),
})

export type ProfileFormValues = z.infer<typeof profileSchema>

export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, 'Enter your current password.'),
    newPassword: newPasswordSchema,
    confirmPassword: z.string().min(1, 'Confirm your new password.'),
  })
  .refine((values) => values.newPassword === values.confirmPassword, {
    message: 'Passwords do not match.',
    path: ['confirmPassword'],
  })
  .refine((values) => values.newPassword !== values.currentPassword, {
    message: 'Choose a password different from your current one.',
    path: ['newPassword'],
  })

export type ChangePasswordFormValues = z.infer<typeof changePasswordSchema>

export const changeEmailSchema = z.object({
  newEmail: emailSchema,
  currentPassword: z.string().min(1, 'Enter your current password.'),
})

export type ChangeEmailFormValues = z.infer<typeof changeEmailSchema>
