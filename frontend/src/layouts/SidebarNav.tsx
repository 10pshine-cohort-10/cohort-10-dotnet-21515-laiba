import { Link, useLocation } from 'react-router-dom'
import { cn } from '../utils/cn'
import type { NavSection } from './navigation'

interface SidebarNavProps {
  sections: NavSection[]
  onNavigate?: () => void
}

export function SidebarNav({ sections, onNavigate }: SidebarNavProps) {
  const { pathname } = useLocation()

  return (
    <nav aria-label="Main" className="flex flex-col gap-6 px-3">
      {sections.map((section) => (
        <div key={section.label} className="flex flex-col gap-1">
          <p className="px-3 pb-1 text-[11px] font-semibold tracking-wider text-text-muted uppercase">
            {section.label}
          </p>
          <ul className="flex flex-col gap-0.5">
            {section.items.map(({ to, label, icon: Icon, isActive }) => {
              const active = isActive(pathname)
              return (
                <li key={to}>
                  <Link
                    to={to}
                    onClick={onNavigate}
                    aria-current={active ? 'page' : undefined}
                    className={cn(
                      'relative flex items-center gap-3 rounded-sm px-3 py-2 text-sm font-medium transition-colors duration-150',
                      'focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-primary',
                      active
                        ? 'bg-primary/10 text-primary before:absolute before:inset-y-1.5 before:left-0 before:w-0.5 before:rounded-full before:bg-primary'
                        : 'text-text-muted hover:bg-surface-2 hover:text-text',
                    )}
                  >
                    <Icon aria-hidden="true" className="size-4 shrink-0" />
                    {label}
                  </Link>
                </li>
              )
            })}
          </ul>
        </div>
      ))}
    </nav>
  )
}
