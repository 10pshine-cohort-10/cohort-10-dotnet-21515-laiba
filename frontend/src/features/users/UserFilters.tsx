import { Search } from 'lucide-react'
import { useEffect, useState } from 'react'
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

  // Follow the URL when it changes on its own (back and forward buttons).
  const [syncedSearch, setSyncedSearch] = useState(search)
  if (search !== syncedSearch) {
    setSyncedSearch(search)
    setText(search)
  }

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
