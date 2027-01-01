import { ImageUp, Trash2 } from 'lucide-react'
import { useEffect, useRef, useState, type ChangeEvent } from 'react'
import { toApiError } from '../../api/errors'
import { Alert } from '../../components/ui/Alert'
import { Avatar } from '../../components/ui/Avatar'
import { Button } from '../../components/ui/Button'
import { ConfirmDialog } from '../../components/ui/ConfirmDialog'
import { useToast } from '../../components/ui/toastContext'
import type { Profile } from '../../types/profile'
import { useRemoveAvatar, useUploadAvatar } from './api'
import { AVATAR_TYPES, avatarFileError } from './avatarFile'

interface Preview {
  file: File
  url: string
}

/** Choose a picture, preview it, then save or cancel; or remove the current one. */
export function AvatarEditor({ profile }: { profile: Profile }) {
  const { showToast } = useToast()
  const upload = useUploadAvatar()
  const remove = useRemoveAvatar()
  const input = useRef<HTMLInputElement>(null)
  const [preview, setPreview] = useState<Preview | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [confirmRemove, setConfirmRemove] = useState(false)

  // A preview's object URL holds the file in memory until it is revoked.
  useEffect(() => {
    if (!preview) {
      return
    }
    return () => URL.revokeObjectURL(preview.url)
  }, [preview])

  const choose = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    // Clear the input so choosing the same file again still fires a change.
    event.target.value = ''
    if (!file) {
      return
    }
    const problem = avatarFileError(file)
    setError(problem)
    setPreview(problem ? null : { file, url: URL.createObjectURL(file) })
  }

  const save = () => {
    if (!preview) {
      return
    }
    setError(null)
    upload.mutate(preview.file, {
      onSuccess: () => {
        setPreview(null)
        showToast('Profile picture updated.', 'success')
      },
      onError: (failure) => {
        const apiError = toApiError(failure)
        setError(apiError.fieldErrors.file?.join(' ') ?? apiError.message)
      },
    })
  }

  const confirmRemoval = () => {
    remove.mutate(undefined, {
      onSuccess: () => {
        setConfirmRemove(false)
        showToast('Profile picture removed.', 'success')
      },
      onError: (failure) => {
        setConfirmRemove(false)
        setError(toApiError(failure).message)
      },
    })
  }

  return (
    <div className="flex flex-col items-center gap-4 text-center sm:flex-row sm:items-center sm:text-left">
      <Avatar name={profile.name} src={preview?.url ?? profile.avatarUrl} size="xl" />
      <div className="flex min-w-0 flex-col gap-3">
        <div>
          <p className="text-sm font-medium text-text">
            {preview ? 'Preview of your new picture' : 'Profile picture'}
          </p>
          <p className="text-xs text-text-muted">
            PNG, JPEG or WebP, up to 2 MB, at least 64 px wide.
          </p>
        </div>
        <input
          ref={input}
          id="avatar-file"
          type="file"
          accept={AVATAR_TYPES.join(',')}
          className="sr-only"
          aria-label="Choose a profile picture"
          tabIndex={-1}
          onChange={choose}
        />
        <div className="flex flex-wrap justify-center gap-2 sm:justify-start">
          {preview ? (
            <>
              <Button size="sm" loading={upload.isPending} onClick={save}>
                Save picture
              </Button>
              <Button
                size="sm"
                variant="secondary"
                disabled={upload.isPending}
                onClick={() => {
                  setPreview(null)
                  setError(null)
                }}
              >
                Cancel
              </Button>
            </>
          ) : (
            <>
              <Button
                size="sm"
                variant="secondary"
                icon={<ImageUp aria-hidden="true" className="size-4" />}
                onClick={() => input.current?.click()}
              >
                {profile.avatarUrl ? 'Change picture' : 'Upload picture'}
              </Button>
              {profile.avatarUrl && (
                <Button
                  size="sm"
                  variant="ghost"
                  icon={<Trash2 aria-hidden="true" className="size-4" />}
                  onClick={() => setConfirmRemove(true)}
                >
                  Remove
                </Button>
              )}
            </>
          )}
        </div>
        {error && <Alert>{error}</Alert>}
      </div>

      <ConfirmDialog
        open={confirmRemove}
        title="Remove your profile picture?"
        confirmLabel="Remove picture"
        onConfirm={confirmRemoval}
        onCancel={() => setConfirmRemove(false)}
        pending={remove.isPending}
      >
        <p className="text-sm text-text-muted">
          Your initials are shown instead until you upload a new one.
        </p>
      </ConfirmDialog>
    </div>
  )
}
