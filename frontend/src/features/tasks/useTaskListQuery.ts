import { useCallback, useMemo } from 'react'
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

  // Each change starts from the URL as it is now, so a delayed search never undoes a newer filter change.
  const apply = useCallback(
    (change: QueryChange, options?: { replace?: boolean }) =>
      setSearchParams(
        (current) => toSearchParams(updateTaskQuery(parseTaskQuery(current), change)),
        options,
      ),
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
