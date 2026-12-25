import { act, fireEvent, screen, within } from '@testing-library/react'
import { adminUser, normalUser, renderWithProviders } from '../test/renderWithProviders'
import { AdminLayout } from './AdminLayout'
import { MemberLayout } from './MemberLayout'

function navLinks() {
  const nav = screen.getByRole('navigation', { name: 'Main' })
  return within(nav)
    .getAllByRole('link')
    .map((link) => [link.textContent, link.getAttribute('href')])
}

function currentPage() {
  const nav = screen.getByRole('navigation', { name: 'Main' })
  return within(nav)
    .getAllByRole('link')
    .filter((link) => link.getAttribute('aria-current') === 'page')
    .map((link) => link.textContent)
}

describe('Admin navigation', () => {
  const renderAdmin = (path: string) =>
    renderWithProviders(<AdminLayout />, { user: adminUser, path: '/admin/*', initialEntry: path })

  it('offers every Admin section', () => {
    renderAdmin('/admin/dashboard')

    expect(navLinks()).toEqual([
      ['Overview', '/admin/dashboard'],
      ['All tasks', '/admin/tasks'],
      ['Create task', '/admin/tasks/new'],
      ['Team members', '/admin/team'],
      ['User management', '/admin/users'],
      ['Categories', '/admin/categories'],
      ['Profile', '/admin/profile'],
    ])
    expect(screen.getByText('Admin console', { selector: 'span.lg\\:inline' })).toBeInTheDocument()
  })

  it.each([
    ['/admin/dashboard', 'Overview'],
    ['/admin/tasks?status=Pending', 'All tasks'],
    ['/admin/tasks/d0000000-0000-4000-8000-000000000001/edit', 'All tasks'],
    ['/admin/tasks/new', 'Create task'],
    ['/admin/team', 'Team members'],
    ['/admin/profile', 'Profile'],
  ])('marks only the current section on %s', (path, section) => {
    renderAdmin(path)

    expect(currentPage()).toEqual([section])
  })
})

describe('member navigation', () => {
  it('offers only the member sections', () => {
    renderWithProviders(<MemberLayout />, {
      user: normalUser,
      path: '/my-tasks',
    })

    expect(navLinks()).toEqual([
      ['My tasks', '/my-tasks'],
      ['Profile', '/profile'],
    ])
    expect(currentPage()).toEqual(['My tasks'])
    expect(screen.queryByRole('link', { name: /Overview|Team|Categories|Create/ })).toBeNull()
  })
})

describe('account menu', () => {
  it("links to the user's own profile", () => {
    const { router } = renderWithProviders(<MemberLayout />, {
      user: normalUser,
      path: '/my-tasks',
      routes: [{ path: '/profile', element: <p>Profile page</p> }],
    })

    const toggle = screen.getByRole('button', { name: /Account menu/ })
    fireEvent.click(toggle)
    const menu = document.getElementById(toggle.getAttribute('aria-controls')!)!
    expect(within(menu).getByRole('button', { name: 'Sign out' })).toBeInTheDocument()
    fireEvent.click(within(menu).getByRole('link', { name: 'Profile' }))

    expect(router.state.location.pathname).toBe('/profile')
  })
})

describe('mobile navigation', () => {
  it('opens as a dialog and closes after choosing a page', () => {
    renderWithProviders(<AdminLayout />, {
      user: adminUser,
      path: '/admin/*',
      initialEntry: '/admin/dashboard',
    })

    fireEvent.click(screen.getByRole('button', { name: 'Open navigation' }))
    const drawer = screen.getByRole('dialog', { name: 'Navigation' })
    fireEvent.click(within(drawer).getByRole('link', { name: 'Team members' }))

    expect(screen.queryByRole('dialog', { name: 'Navigation' })).not.toBeInTheDocument()
  })
})

describe('account menu keyboard use', () => {
  function openMenu() {
    renderWithProviders(<MemberLayout />, { user: normalUser, path: '/my-tasks' })
    const toggle = screen.getByRole('button', { name: /Account menu/ })
    fireEvent.click(toggle)
    const menu = document.getElementById(toggle.getAttribute('aria-controls')!)!
    return { toggle, menu }
  }

  it('returns focus to the menu button when Escape closes the menu from inside it', () => {
    const { toggle, menu } = openMenu()
    within(menu).getByRole('link', { name: 'Profile' }).focus()

    fireEvent.keyDown(document, { key: 'Escape' })

    expect(document.getElementById(toggle.getAttribute('aria-controls')!)).not.toBeInTheDocument()
    expect(toggle).toHaveFocus()
  })

  it('leaves focus where it is when Escape is pressed with focus outside the menu', () => {
    const { toggle } = openMenu()
    const skipLink = screen.getByRole('link', { name: 'Skip to content' })
    skipLink.focus()

    fireEvent.keyDown(document, { key: 'Escape' })

    expect(document.getElementById(toggle.getAttribute('aria-controls')!)).not.toBeInTheDocument()
    expect(skipLink).toHaveFocus()
  })

  it('does not take focus from what was clicked outside the menu', () => {
    const { toggle, menu } = openMenu()
    within(menu).getByRole('link', { name: 'Profile' }).focus()
    const skipLink = screen.getByRole('link', { name: 'Skip to content' })

    fireEvent.mouseDown(skipLink)
    skipLink.focus()

    expect(document.getElementById(toggle.getAttribute('aria-controls')!)).not.toBeInTheDocument()
    expect(skipLink).toHaveFocus()
  })
})

describe('mobile navigation at the desktop breakpoint', () => {
  /** A matchMedia whose lg query can be switched, as resizing the window would. */
  function fakeMatchMedia() {
    let desktop = false
    const listeners = new Set<() => void>()
    vi.stubGlobal('matchMedia', (query: string) => ({
      get matches() {
        return query === '(min-width: 64rem)' ? desktop : false
      },
      media: query,
      addEventListener: (_: string, listener: () => void) => listeners.add(listener),
      removeEventListener: (_: string, listener: () => void) => listeners.delete(listener),
    }))
    return (value: boolean) => {
      desktop = value
      listeners.forEach((listener) => listener())
    }
  }

  afterEach(() => vi.unstubAllGlobals())

  it('closes the drawer, so the page is not left inert, when the window widens to desktop', () => {
    const setDesktop = fakeMatchMedia()
    renderWithProviders(<AdminLayout />, {
      user: adminUser,
      path: '/admin/*',
      initialEntry: '/admin/dashboard',
    })
    fireEvent.click(screen.getByRole('button', { name: 'Open navigation' }))
    const page = screen.getByRole('main').parentElement!
    expect(page).toHaveAttribute('inert')

    act(() => setDesktop(true))

    expect(screen.queryByRole('dialog', { name: 'Navigation' })).not.toBeInTheDocument()
    expect(page).not.toHaveAttribute('inert')
    expect(screen.getByRole('button', { name: 'Open navigation' })).toHaveAttribute(
      'aria-expanded',
      'false',
    )

    // Narrowing again keeps it closed until it is opened.
    act(() => setDesktop(false))
    expect(screen.queryByRole('dialog', { name: 'Navigation' })).not.toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Open navigation' }))
    expect(screen.getByRole('dialog', { name: 'Navigation' })).toBeInTheDocument()
    expect(page).toHaveAttribute('inert')
  })
})
