// The backend checks the file's real content and dimensions too; these checks only save a pointless upload.
export const AVATAR_TYPES = ['image/png', 'image/jpeg', 'image/webp'] as const
export const AVATAR_MAX_BYTES = 2 * 1024 * 1024

/** Why a chosen file cannot be a profile picture, or `null` when it may be uploaded. */
export function avatarFileError(file: File): string | null {
  if (!AVATAR_TYPES.some((type) => type === file.type)) {
    return 'Choose a PNG, JPEG or WebP image.'
  }
  if (file.size > AVATAR_MAX_BYTES) {
    return 'The picture must be 2 MB or smaller.'
  }
  return null
}
