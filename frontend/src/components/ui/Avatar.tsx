import { useState } from 'react'
import { apiAssetUrl } from '../../utils/assetUrl'
import { cn } from '../../utils/cn'
import { initials } from '../../utils/initials'

interface AvatarProps {
  name: string
  /** The picture: a path from the API (`/api/avatars/...`) or a local preview URL (`blob:`). */
  src?: string | null
  size?: 'sm' | 'md' | 'lg' | 'xl'
  className?: string
}

const sizes = {
  sm: 'size-7 text-[11px]',
  md: 'size-8 text-xs',
  lg: 'size-14 text-lg',
  xl: 'size-24 text-2xl',
}

function resolve(src: string | null | undefined): string | undefined {
  return src?.startsWith('blob:') ? src : apiAssetUrl(src)
}

/**
 * A person's picture, or their initials when there is none or it fails to load. Decorative: the name is
 * always shown or announced next to it.
 */
export function Avatar({ name, src, size = 'md', className }: AvatarProps) {
  const url = resolve(src)
  const [failedUrl, setFailedUrl] = useState<string | null>(null)
  const classes = cn(
    'inline-flex shrink-0 items-center justify-center overflow-hidden rounded-full bg-primary/10 font-semibold text-primary',
    sizes[size],
    className,
  )

  if (url && url !== failedUrl) {
    return (
      <span aria-hidden="true" className={classes}>
        <img
          src={url}
          alt=""
          className="size-full object-cover"
          onError={() => setFailedUrl(url)}
        />
      </span>
    )
  }

  return (
    <span aria-hidden="true" className={classes}>
      {initials(name)}
    </span>
  )
}
