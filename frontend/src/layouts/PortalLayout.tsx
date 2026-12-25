import { Menu, X } from 'lucide-react'
import { Suspense, useState } from 'react'
import { Outlet } from 'react-router-dom'
import { Avatar } from '../components/ui/Avatar'
import { Spinner } from '../components/ui/Spinner'
import { useAuth } from '../hooks/useAuth'
import { useMediaQuery } from '../hooks/useMediaQuery'
import { BrandMark } from './BrandMark'
import type { NavSection } from './navigation'
import { SidebarNav } from './SidebarNav'
import { UserMenu } from './UserMenu'

interface PortalLayoutProps {
  /** Names the portal, e.g. "Admin console", in the sidebar and the top bar. */
  portalLabel: string
  sections: NavSection[]
}

function SignedInAs() {
  const { user } = useAuth()
  if (!user) {
    return null
  }
  return (
    <div className="flex items-center gap-3 border-t border-border px-6 py-4">
      <Avatar name={user.name} src={user.avatarUrl} />
      <div className="min-w-0">
        <p className="truncate text-sm font-medium text-text">{user.name}</p>
        <p className="truncate text-xs text-text-muted">{user.email}</p>
      </div>
    </div>
  )
}

/** The signed-in shell shared by both portals: sidebar, top bar, mobile drawer and the page itself. */
export function PortalLayout({ portalLabel, sections }: PortalLayoutProps) {
  const [drawerOpen, setDrawerOpen] = useState(false)
  const closeDrawer = () => setDrawerOpen(false)
  // The drawer exists only below the lg breakpoint (Tailwind's 64rem); widening the window closes it, so it
  // cannot leave the page inert while hidden. Without matchMedia the layout counts as narrow.
  const isDesktop = useMediaQuery('(min-width: 64rem)', false)
  if (isDesktop && drawerOpen) {
    setDrawerOpen(false)
  }

  const brand = (
    <div className="flex flex-col gap-0.5">
      <BrandMark />
      <span className="pl-10 text-xs text-text-muted">{portalLabel}</span>
    </div>
  )

  return (
    <div className="min-h-svh bg-bg">
      <a
        href="#main-content"
        className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50 focus:rounded-sm focus:bg-surface focus:px-4 focus:py-2"
      >
        Skip to content
      </a>

      {/* Desktop sidebar */}
      <aside className="fixed inset-y-0 left-0 hidden w-64 flex-col border-r border-border bg-surface lg:flex">
        <div className="flex h-16 items-center border-b border-border px-6">{brand}</div>
        <div className="flex-1 overflow-y-auto py-6">
          <SidebarNav sections={sections} />
        </div>
        <SignedInAs />
      </aside>

      {/* Mobile and tablet drawer */}
      {drawerOpen && (
        <div
          className="fixed inset-0 z-40 lg:hidden"
          onKeyDown={(event) => event.key === 'Escape' && closeDrawer()}
        >
          <div aria-hidden="true" className="absolute inset-0 bg-text/40" onClick={closeDrawer} />
          <div
            role="dialog"
            aria-modal="true"
            aria-label="Navigation"
            className="relative flex h-full w-72 max-w-[85vw] flex-col border-r border-border bg-surface shadow-overlay"
          >
            <div className="flex h-16 items-center justify-between border-b border-border px-6">
              {brand}
              <button
                type="button"
                onClick={closeDrawer}
                aria-label="Close navigation"
                autoFocus
                className="rounded-sm p-1 text-text-muted hover:bg-surface-2 hover:text-text"
              >
                <X aria-hidden="true" className="size-5" />
              </button>
            </div>
            <div className="flex-1 overflow-y-auto py-6">
              <SidebarNav sections={sections} onNavigate={closeDrawer} />
            </div>
            <SignedInAs />
          </div>
        </div>
      )}

      {/* inert keeps keyboard focus inside the open drawer, as aria-modal promises. */}
      <div className="lg:pl-64" inert={drawerOpen}>
        <header className="sticky top-0 z-30 flex h-16 items-center justify-between gap-4 border-b border-border bg-surface/95 px-4 backdrop-blur sm:px-6 lg:px-8">
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={() => setDrawerOpen(true)}
              aria-label="Open navigation"
              aria-expanded={drawerOpen}
              className="rounded-sm p-2 text-text-muted hover:bg-surface-2 hover:text-text lg:hidden"
            >
              <Menu aria-hidden="true" className="size-5" />
            </button>
            <span className="lg:hidden">
              <BrandMark />
            </span>
            <span className="hidden text-sm font-medium text-text-muted lg:inline">
              {portalLabel}
            </span>
          </div>
          <UserMenu />
        </header>

        <main
          id="main-content"
          className="mx-auto w-full max-w-7xl px-4 py-6 sm:px-6 lg:px-8 lg:py-8"
        >
          <Suspense
            fallback={<Spinner label="Loading page" className="flex justify-center py-12" />}
          >
            <Outlet />
          </Suspense>
        </main>
      </div>
    </div>
  )
}
