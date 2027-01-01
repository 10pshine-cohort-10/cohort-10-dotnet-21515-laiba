import type { LucideIcon } from 'lucide-react'

export interface NavItem {
  to: string
  label: string
  icon: LucideIcon
  isActive: (pathname: string) => boolean
}

export interface NavSection {
  label: string
  items: NavItem[]
}

/** Active on `path` itself and every page below it. */
export function activeWithin(path: string) {
  return (pathname: string) => pathname === path || pathname.startsWith(`${path}/`)
}
