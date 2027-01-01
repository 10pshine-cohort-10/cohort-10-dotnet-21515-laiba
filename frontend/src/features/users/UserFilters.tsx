import { Search } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useLocation, useNavigationType } from 'react-router-dom'
import { Card } from '../../components/ui/Card'
import { Input } from '../../components/ui/Input'
import { Select } from '../../components/ui/Select'
import { ROLES, type Role } from '../../types/user'
import { roleFilter, SEARCH_MAX_LENGTH } from './userSearchParams'

const ROLE_OPTIONS = ROLES.map((role) => ({ value: role, label: role }))

/** Waits this long after the last keystroke before searching, so typing does not send a request per key. */
export const SEARCH_DELAY_MS = 300

interface UserFiltersProps {
  search: string
  role: Role | undefined
  onSearchChange: (search: string) => void
  onRoleChange: (role: Role | undefined) => void
}

export function UserFilters({ search, role, onSearchChange, onRoleChange }: UserFiltersProps) {
  const [text, setText] = useState(search)
  const location = useLocation()
  const navigationType = useNavigationType()

  // Follow the URL's search when it changes (a search sent from here, or the back and forward buttons).
  const [syncedSearch, setSyncedSearch] = useState(search)
  // Back and forward also drop a search still waiting to be sent, even when only the role or page changed:
  // otherwise it would be written into the page the user went back to. The user's own changes (a role or a
  // page chosen while typing) keep it, and it is then sent with them.
  const [seenLocation, setSeenLocation] = useState(location.key)
  if (search !== syncedSearch || location.key !== seenLocation) {
    setSyncedSearch(search)
    setSeenLocation(location.key)
    if (search !== syncedSearch || navigationType === 'POP') {
      setText(search)
    }
  }

  // Restarted whenever the URL (and so onSearchChange) changes, so the search is sent with the current role
  // and page, never ones captured before a newer change.
  useEffect(() => {
    const value = text.trim()
    if (value === search) {
      return
    }
    const timer = window.setTimeout(() => onSearchChange(value), SEARCH_DELAY_MS)
    return () => window.clearTimeout(timer)
  }, [text, search, onSearchChange])

  return (
    <Card className="flex flex-col gap-4 p-4 sm:flex-row sm:items-end">
      <div className="relative flex-1">
        <Input
          id="users-search"
          label="Search"
          type="search"
          placeholder="Name or email"
          maxLength={SEARCH_MAX_LENGTH}
          value={text}
          onChange={(event) => setText(event.target.value)}
          className="pl-9"
        />
        <Search
          aria-hidden="true"
          className="pointer-events-none absolute bottom-3 left-3 size-4 text-text-muted"
        />
      </div>
      <Select
        id="users-role"
        label="Role"
        placeholder="All roles"
        options={ROLE_OPTIONS}
        value={role ?? ''}
        onChange={(event) => onRoleChange(roleFilter(event.target.value))}
        className="sm:w-48"
      />
    </Card>
  )
}
