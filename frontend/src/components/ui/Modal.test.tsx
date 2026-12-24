import { fireEvent, render, screen } from '@testing-library/react'
import { useState, type ReactNode } from 'react'
import { Button } from './Button'
import { Modal } from './Modal'

interface HarnessProps {
  body?: ReactNode
  footer?: ReactNode
  dismissible?: boolean
}

/** A page with a button that opens the dialog, and something focusable behind it. */
function Harness({ body = 'Body text', footer, dismissible }: HarnessProps) {
  const [open, setOpen] = useState(false)
  return (
    <>
      <button onClick={() => setOpen(true)}>Open</button>
      <a href="#behind">Behind the dialog</a>
      <Modal
        open={open}
        title="Edit task"
        onClose={() => setOpen(false)}
        footer={footer}
        dismissible={dismissible}
      >
        {body}
      </Modal>
    </>
  )
}

function openDialog() {
  // A real click also focuses the button; jsdom's does not.
  const opener = screen.getByRole('button', { name: 'Open' })
  opener.focus()
  fireEvent.click(opener)
  return screen.getByRole('dialog', { name: 'Edit task' })
}

afterEach(() => {
  document.body.style.overflow = ''
})

describe('Modal', () => {
  it('is a labelled modal dialog that closes on Esc and returns focus to the opener', () => {
    render(<Harness />)

    const dialog = openDialog()
    expect(dialog).toHaveAttribute('aria-modal', 'true')
    fireEvent.keyDown(dialog, { key: 'Escape' })

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Open' })).toHaveFocus()
  })

  it('stops the page behind it from scrolling, and restores the previous setting when it closes', () => {
    document.body.style.overflow = 'scroll'
    render(<Harness />)

    const dialog = openDialog()
    expect(document.body.style.overflow).toBe('hidden')
    fireEvent.keyDown(dialog, { key: 'Escape' })

    expect(document.body.style.overflow).toBe('scroll')
  })

  it('restores scrolling when it is removed while open', () => {
    const { unmount } = render(<Harness />)
    openDialog()

    unmount()

    expect(document.body.style.overflow).toBe('')
  })

  it('can take focus itself', () => {
    render(<Harness />)

    expect(openDialog()).toHaveAttribute('tabindex', '-1')
  })

  it('focuses the element marked data-autofocus', () => {
    render(<Harness footer={<Button data-autofocus>Cancel</Button>} />)

    openDialog()

    expect(screen.getByRole('button', { name: 'Cancel' })).toHaveFocus()
  })

  it('focuses the panel, never another button, when the marked element is disabled', () => {
    render(
      <Harness
        dismissible={false}
        footer={
          <>
            <Button data-autofocus disabled>
              Cancel
            </Button>
            <Button variant="danger">Delete</Button>
          </>
        }
      />,
    )

    const dialog = openDialog()

    expect(dialog).toHaveFocus()
    expect(screen.getByRole('button', { name: 'Delete' })).not.toHaveFocus()
  })

  it('focuses the first focusable element when none is marked', () => {
    render(<Harness />)

    openDialog()

    expect(screen.getByRole('button', { name: 'Close' })).toHaveFocus()
  })

  it('keeps focus on the panel when Tab is pressed and nothing inside can take focus', () => {
    render(<Harness dismissible={false} />)
    const dialog = openDialog()
    expect(dialog).toHaveFocus()

    const tab = fireEvent.keyDown(dialog, { key: 'Tab' })
    const shiftTab = fireEvent.keyDown(dialog, { key: 'Tab', shiftKey: true })

    // fireEvent returns false when the default action (moving focus) was prevented.
    expect(tab).toBe(false)
    expect(shiftTab).toBe(false)
    expect(dialog).toHaveFocus()
  })

  it('moves focus from the panel into the dialog, in both directions, rather than out of it', () => {
    render(
      <Harness
        dismissible={false}
        footer={
          <>
            <Button data-autofocus disabled>
              Cancel
            </Button>
            <Button>Save</Button>
          </>
        }
      />,
    )
    const dialog = openDialog()

    fireEvent.keyDown(dialog, { key: 'Tab', shiftKey: true })
    expect(screen.getByRole('button', { name: 'Save' })).toHaveFocus()

    dialog.focus()
    fireEvent.keyDown(dialog, { key: 'Tab' })
    expect(screen.getByRole('button', { name: 'Save' })).toHaveFocus()
  })

  it('wraps Tab from the last focusable element to the first, and Shift+Tab back', () => {
    render(<Harness footer={<Button>Save</Button>} />)
    openDialog()
    const close = screen.getByRole('button', { name: 'Close' })
    const save = screen.getByRole('button', { name: 'Save' })

    save.focus()
    fireEvent.keyDown(save, { key: 'Tab' })
    expect(close).toHaveFocus()

    fireEvent.keyDown(close, { key: 'Tab', shiftKey: true })
    expect(save).toHaveFocus()
  })
})
