import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Alert } from '../../components/ui/Alert'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Textarea } from '../../components/ui/Textarea'
import { useToast } from '../../components/ui/toastContext'
import type { Profile } from '../../types/profile'
import { applyServerErrors } from '../../utils/formErrors'
import { useUpdateProfile } from './api'
import { BIO_MAX_LENGTH, profileSchema, type ProfileFormValues } from './schemas'

const FIELDS = ['name', 'bio', 'phoneNumber'] as const

function toValues(profile: Profile): ProfileFormValues {
  return { name: profile.name, bio: profile.bio ?? '', phoneNumber: profile.phoneNumber ?? '' }
}

/** Name, bio and phone number. Save stays off until something changed; Cancel restores the saved values. */
export function ProfileDetailsForm({ profile }: { profile: Profile }) {
  const { showToast } = useToast()
  const update = useUpdateProfile()
  const [formErrors, setFormErrors] = useState<string[]>([])
  const {
    register,
    handleSubmit,
    reset,
    setError,
    control,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<ProfileFormValues>({
    resolver: zodResolver(profileSchema),
    // The form mounts once the profile has loaded; after a save it is reset to the saved values.
    defaultValues: toValues(profile),
  })

  const submit = handleSubmit(async (values) => {
    setFormErrors([])
    try {
      const saved = await update.mutateAsync({
        name: values.name,
        bio: values.bio || null,
        phoneNumber: values.phoneNumber || null,
      })
      reset(toValues(saved))
      showToast('Profile saved.', 'success')
    } catch (error) {
      setFormErrors(applyServerErrors(error, setError, FIELDS))
    }
  })

  const bioLength = useWatch({ control, name: 'bio' }).length

  return (
    <form onSubmit={submit} noValidate className="flex flex-col gap-4">
      {formErrors.length > 0 && <Alert>{formErrors.join(' ')}</Alert>}
      <Input
        id="profile-name"
        label="Full name"
        autoComplete="name"
        required
        error={errors.name?.message}
        {...register('name')}
      />
      <Textarea
        id="profile-bio"
        label="Short bio"
        hint={`${bioLength}/${BIO_MAX_LENGTH} characters. Optional.`}
        className="min-h-24"
        error={errors.bio?.message}
        {...register('bio')}
      />
      <Input
        id="profile-phone"
        label="Contact number"
        type="tel"
        autoComplete="tel"
        hint="Optional."
        error={errors.phoneNumber?.message}
        {...register('phoneNumber')}
      />
      <div className="flex flex-wrap justify-end gap-2">
        <Button
          variant="secondary"
          disabled={!isDirty || isSubmitting}
          onClick={() => {
            reset(toValues(profile))
            setFormErrors([])
          }}
        >
          Cancel
        </Button>
        <Button type="submit" loading={isSubmitting} disabled={!isDirty}>
          Save changes
        </Button>
      </div>
    </form>
  )
}
