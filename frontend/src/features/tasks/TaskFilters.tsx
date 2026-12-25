import { Search, X } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Button } from '../../components/ui/Button'
import { Card } from '../../components/ui/Card'
import { Select } from '../../components/ui/Select'
import type { TaskQuery } from '../../types/task'
import { useCategories } from './api'
import { PRIORITY_OPTIONS, STATUS_OPTIONS } from './taskLabels'
import { hasActiveFilters, SEARCH_MAX_LENGTH, type TaskFilterName } from './taskSearchParams'

const SEARCH_DELAY_MS = 300

interface TaskFiltersProps {
  query: TaskQuery
  onFilterChange: (filter: TaskFilterName, value: string) => void
  onSearchChange: (search: string) => void
  onClear: () => void
}

export function TaskFilters({ query, onFilterChange, onSearchChange, onClear }: TaskFiltersProps) {
  const categories = useCategories()
  const urlSearch = query.search ?? ''
  const [searchText, setSearchText] = useState(urlSearch)
  // The URL value this component last saw, and the value it last wrote itself (until the URL shows it).
  const [seenSearch, setSeenSearch] = useState(urlSearch)
  const [writtenSearch, setWrittenSearch] = useState<string | null>(null)
  const timer = useRef<number | undefined>(undefined)
  const latestUrlSearch = useRef(urlSearch)
  // The same as `writtenSearch`, for the effect below.
  const pendingWrite = useRef<string | null>(null)

  if (urlSearch !== seenSearch) {
    setSeenSearch(urlSearch)
    setWrittenSearch(null)
    if (urlSearch !== writtenSearch) {
      // Back/forward or "Clear filters" changed the search: show it in the box. (When our own debounced write
      // arrives instead, the box keeps what is in it: it may already have more typing in it.)
      setSearchText(urlSearch)
    }
  }

  useEffect(() => {
    latestUrlSearch.current = urlSearch
    if (urlSearch === pendingWrite.current) {
      // Our own write arrived; a search typed since then is still on its way.
      pendingWrite.current = null
      return
    }
    // Back/forward or "Clear filters": a search still waiting to be written would undo that navigation.
    window.clearTimeout(timer.current)
    pendingWrite.current = null
  }, [urlSearch])

  useEffect(() => () => window.clearTimeout(timer.current), [])

  const changeSearch = (value: string) => {
    setSearchText(value)
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(() => {
      const normalized = value.trim().slice(0, SEARCH_MAX_LENGTH)
      // Router updates run as a transition, so the URL can lag behind this render; remember the write so its
      // arrival is not mistaken for back/forward. Writing the current value changes nothing, so skip it.
      if (normalized !== latestUrlSearch.current) {
        pendingWrite.current = normalized
        setWrittenSearch(normalized)
        onSearchChange(value)
      }
    }, SEARCH_DELAY_MS)
  }

  const clear = () => {
    window.clearTimeout(timer.current)
    setSearchText('')
    pendingWrite.current = null
    setWrittenSearch(null)
    onClear()
  }

  const categoryOptions = (categories.data ?? []).map((category) => ({
    value: category.id,
    label: category.name,
  }))

  return (
    <Card className="flex flex-col gap-4 p-4 lg:flex-row lg:items-end">
      <div className="flex flex-1 flex-col gap-2">
        <label htmlFor="task-search" className="text-sm font-medium text-text">
          Search
        </label>
        <div className="relative">
          <Search
            aria-hidden="true"
            className="pointer-events-none absolute top-1/2 left-4 size-4 -translate-y-1/2 text-text-muted"
          />
          <input
            id="task-search"
            type="search"
            value={searchText}
            maxLength={SEARCH_MAX_LENGTH}
            placeholder="Search by title"
            onChange={(event) => changeSearch(event.target.value)}
            className="h-10 w-full rounded-sm border border-border bg-surface pr-4 pl-10 text-sm text-text placeholder:text-text-muted transition-colors duration-150 focus:border-primary focus:outline-2 focus:outline-primary/30"
          />
        </div>
      </div>
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3 lg:w-auto lg:flex-none">
        <Select
          id="filter-status"
          label="Status"
          placeholder="All statuses"
          options={STATUS_OPTIONS}
          value={query.status ?? ''}
          onChange={(event) => onFilterChange('status', event.target.value)}
          className="lg:w-40"
        />
        <Select
          id="filter-priority"
          label="Priority"
          placeholder="All priorities"
          options={PRIORITY_OPTIONS}
          value={query.priority ?? ''}
          onChange={(event) => onFilterChange('priority', event.target.value)}
          className="lg:w-40"
        />
        <Select
          id="filter-category"
          label="Category"
          placeholder={categories.isError ? 'Categories unavailable' : 'All categories'}
          options={categoryOptions}
          value={query.categoryId ?? ''}
          disabled={categories.isPending || categories.isError}
          onChange={(event) => onFilterChange('categoryId', event.target.value)}
          className="lg:w-44"
        />
      </div>
      {hasActiveFilters(query) && (
        <Button variant="ghost" icon={<X aria-hidden="true" className="size-4" />} onClick={clear}>
          Clear filters
        </Button>
      )}
    </Card>
  )
}
