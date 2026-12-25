import { X } from 'lucide-react'
import { useEffect, useId, useRef, type KeyboardEvent, type ReactNode } from 'react'
import { createPortal } from 'react-dom'

const FOCUSABLE =
  'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'

// Open dialogs share one scroll lock: the page's own overflow is saved when the first one opens and restored
// only when the last one closes, whatever order they close in.
let scrollLocks = 0
let overflowBeforeLock = ''

function lockPageScroll(): void {
  if (scrollLocks === 0) {
    overflowBeforeLock = document.body.style.overflow
    document.body.style.overflow = 'hidden'
  }
  scrollLocks += 1
}

function unlockPageScroll(): void {
  scrollLocks = Math.max(scrollLocks - 1, 0)
  if (scrollLocks === 0) {
    document.body.style.overflow = overflowBeforeLock
  }
}

/** The usable `data-autofocus` element, else the panel; with none marked, the first focusable element. */
function initialFocusTarget(panel: HTMLElement): HTMLElement {
  const marked = panel.querySelector<HTMLElement>('[data-autofocus]')
  if (marked) {
    return marked.matches(FOCUSABLE) ? marked : panel
  }
  return panel.querySelector<HTMLElement>(FOCUSABLE) ?? panel
}

interface ModalProps {
  open: boolean
  title: string
  onClose: () => void
  children: ReactNode
  footer?: ReactNode
  /** Blocks Esc and backdrop dismissal, e.g. while a request is running. */
  dismissible?: boolean
}

/**
 * A dialog that traps focus, closes on Esc and backdrop click, returns focus to where it was opened and stops
 * the page behind it from scrolling. Focus starts on the element marked `data-autofocus`; when that element is
 * disabled, on the panel itself, so it never lands on a button the caller did not choose (such as a destructive
 * one). Without a marked element it starts on the first focusable one, or on the panel.
 */
export function Modal({ open, title, onClose, children, footer, dismissible = true }: ModalProps) {
  const titleId = useId()
  const panelRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) {
      return
    }
    const previouslyFocused =
      document.activeElement instanceof HTMLElement ? document.activeElement : null
    const panel = panelRef.current
    if (panel) {
      initialFocusTarget(panel).focus()
    }
    return () => previouslyFocused?.focus()
  }, [open])

  useEffect(() => {
    if (!open) {
      return
    }
    lockPageScroll()
    return unlockPageScroll
  }, [open])

  if (!open) {
    return null
  }

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === 'Escape' && dismissible) {
      event.stopPropagation()
      onClose()
      return
    }
    const panel = panelRef.current
    if (event.key !== 'Tab' || !panel) {
      return
    }
    const focusable = Array.from(panel.querySelectorAll<HTMLElement>(FOCUSABLE))
    if (focusable.length === 0) {
      // Nothing to move to: keep focus on the panel instead of letting it leave the dialog.
      event.preventDefault()
      panel.focus()
      return
    }
    const first = focusable[0]
    const last = focusable[focusable.length - 1]
    const active = document.activeElement
    // On the panel itself (or anywhere outside the list), Tab moves into the dialog rather than out of it.
    const onPanel = !(active instanceof HTMLElement) || !focusable.includes(active)
    if (event.shiftKey && (active === first || onPanel)) {
      event.preventDefault()
      last.focus()
    } else if (!event.shiftKey && (active === last || onPanel)) {
      event.preventDefault()
      first.focus()
    }
  }

  return createPortal(
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4"
      onKeyDown={handleKeyDown}
    >
      <div
        aria-hidden="true"
        className="absolute inset-0 bg-text/40"
        onClick={dismissible ? onClose : undefined}
      />
      <div
        ref={panelRef}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        tabIndex={-1}
        // Never taller than the viewport: the body scrolls between a fixed heading and footer, and on very short
        // screens (or zoomed in) the whole panel scrolls, so the heading and footer always stay reachable.
        className="relative flex max-h-full w-full max-w-md flex-col overflow-y-auto rounded-md border border-border bg-surface shadow-overlay focus:outline-none"
      >
        <div className="flex shrink-0 items-start justify-between gap-4 border-b border-border px-6 py-4">
          <h2 id={titleId} className="font-heading text-lg font-semibold text-text">
            {title}
          </h2>
          <button
            type="button"
            onClick={onClose}
            disabled={!dismissible}
            aria-label="Close"
            className="rounded-sm p-1 text-text-muted transition-colors duration-150 hover:bg-surface-2 hover:text-text disabled:opacity-60"
          >
            <X aria-hidden="true" className="size-4" />
          </button>
        </div>
        <div className="min-h-16 overflow-y-auto px-6 py-4 text-sm text-text-muted">{children}</div>
        {footer && (
          <div className="flex shrink-0 justify-end gap-2 border-t border-border px-6 py-4">
            {footer}
          </div>
        )}
      </div>
    </div>,
    document.body,
  )
}
