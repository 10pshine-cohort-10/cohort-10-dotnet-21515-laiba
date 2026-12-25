import { useCallback, useLayoutEffect, useMemo, useRef } from 'react'
import { useSearchParams } from 'react-router-dom'
import { parseTaskQuery, toSearchParams, updateTaskQuery } from './taskSearchParams'

type QueryChange = Parameters<typeof updateTaskQuery>[1]

/**
 * The task list's filters, search and page, stored in the URL so they survive reloads, can be shared as
 * links and come back with the browser's back and forward buttons.
 */
export function useTaskListQuery() {
  const [searchParams, setSearchParams] = useSearchParams()
  const query = useMemo(() => parseTaskQuery(searchParams), [searchParams])

  // The newest URL query, including a change written but not yet rendered. setSearchParams' own "current"
  // value is the one from the render that created it, so a delayed search started before a filter change would
  // otherwise be applied to the old URL and undo that change. A layout effect, so it is up to date before any
  // child's effect runs: after Back/Forward the task list may correct its page in the same commit.
  const latest = useRef(searchParams)
  useLayoutEffect(() => {
    latest.current = searchParams
  }, [searchParams])

  // Each change starts from the newest URL, so a delayed search never undoes a newer filter change.
  const apply = useCallback(
    (change: QueryChange, options?: { replace?: boolean }) => {
      const next = toSearchParams(updateTaskQuery(parseTaskQuery(latest.current), change))
      latest.current = next
      setSearchParams(next, options)
    },
    [setSearchParams],
  )

  return {
    query,
    setFilter: useCallback(
      (filter: 'status' | 'priority' | 'categoryId', value: string) => apply({ filter, value }),
      [apply],
    ),
    // Typing replaces the history entry, so Back skips the intermediate searches.
    setSearch: useCallback((search: string) => apply({ search }, { replace: true }), [apply]),
    setPage: useCallback(
      (page: number, options?: { replace?: boolean }) => apply({ page }, options),
      [apply],
    ),
    clearFilters: useCallback(() => apply({ clear: true }), [apply]),
  }
}
