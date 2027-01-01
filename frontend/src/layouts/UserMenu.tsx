import { ChevronDown, LogOut, UserRound } from 'lucide-react'
import { useEffect, useId, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { Avatar } from '../components/ui/Avatar'
import { Badge } from '../components/ui/Badge'
import { useAuth } from '../hooks/useAuth'
import { profilePath } from '../routes/paths'

export function UserMenu() {
  const { user, isAdmin, logout } = useAuth()
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const menuId = useId()

  useEffect(() => {
    if (!open) {
      return
    }
    const closeOnOutsideClick = (event: MouseEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        // Focus inside the menu would be lost when it closes: return it to the button that opened it.
        if (containerRef.current?.contains(document.activeElement)) {
          triggerRef.current?.focus()
        }
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', closeOnOutsideClick)
    document.addEventListener('keydown', closeOnEscape)
    return () => {
      document.removeEventListener('mousedown', closeOnOutsideClick)
      document.removeEventListener('keydown', closeOnEscape)
    }
  }, [open])

  if (!user) {
    return null
  }

  return (
    <div ref={containerRef} className="relative">
      <button
        ref={triggerRef}
        type="button"
        aria-expanded={open}
        aria-controls={menuId}
        onClick={() => setOpen((current) => !current)}
        className="flex items-center gap-2 rounded-sm px-2 py-1 transition-colors duration-150 hover:bg-surface-2"
      >
        <Avatar name={user.name} src={user.avatarUrl} />
        <span className="hidden text-left sm:block">
          <span className="block text-sm font-medium text-text">{user.name}</span>
          <span className="block text-xs text-text-muted">{user.role}</span>
        </span>
        <ChevronDown aria-hidden="true" className="size-4 text-text-muted" />
        <span className="sr-only">Account menu</span>
      </button>

      {open && (
        <div
          id={menuId}
          className="absolute right-0 z-40 mt-2 w-64 rounded-md border border-border bg-surface py-2 shadow-overlay"
        >
          <div className="border-b border-border px-4 pb-2">
            <p className="truncate text-sm font-medium text-text">{user.name}</p>
            <p className="truncate text-xs text-text-muted">{user.email}</p>
            <Badge tone={user.role === 'Admin' ? 'primary' : 'neutral'} className="mt-2">
              {user.role}
            </Badge>
          </div>
          <Link
            to={profilePath(isAdmin)}
            onClick={() => setOpen(false)}
            className="mt-2 flex w-full items-center gap-2 px-4 py-2 text-left text-sm text-text hover:bg-surface-2"
          >
            <UserRound aria-hidden="true" className="size-4 text-text-muted" />
            Profile
          </Link>
          <button
            type="button"
            onClick={logout}
            className="flex w-full items-center gap-2 px-4 py-2 text-left text-sm text-text hover:bg-surface-2"
          >
            <LogOut aria-hidden="true" className="size-4 text-text-muted" />
            Sign out
          </button>
        </div>
      )}
    </div>
  )
}
