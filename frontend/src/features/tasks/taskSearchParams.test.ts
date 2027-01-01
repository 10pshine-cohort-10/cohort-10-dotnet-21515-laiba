import {
  hasActiveFilters,
  parseTaskQuery,
  toSearchParams,
  updateTaskQuery,
} from './taskSearchParams'

const CATEGORY_ID = '6b1f2c1e-0a4d-4c3e-9f2a-1d5e7b8c9a01'

describe('parseTaskQuery', () => {
  it('reads every supported parameter', () => {
    const query = parseTaskQuery(
      new URLSearchParams(
        `page=3&search=%20report%20&status=InProgress&priority=High&categoryId=${CATEGORY_ID}`,
      ),
    )

    expect(query).toEqual({
      page: 3,
      pageSize: 20,
      search: 'report',
      status: 'InProgress',
      priority: 'High',
      categoryId: CATEGORY_ID,
    })
  })

  it('ignores values the backend would reject', () => {
    const query = parseTaskQuery(
      new URLSearchParams('page=0&status=Done&priority=high&categoryId=abc&search=%20%20'),
    )

    expect(query).toEqual({ page: 1, pageSize: 20 })
  })

  it.each(['-1', '1.5', 'abc', '99999999999'])('treats page=%s as page 1', (page) => {
    expect(parseTaskQuery(new URLSearchParams(`page=${page}`)).page).toBe(1)
  })

  it('caps the search at 200 characters', () => {
    const query = parseTaskQuery(new URLSearchParams(`search=${'a'.repeat(250)}`))

    expect(query.search).toHaveLength(200)
  })
})

describe('toSearchParams', () => {
  it('leaves out defaults', () => {
    expect(toSearchParams({ page: 1, pageSize: 20 }).toString()).toBe('')
  })

  it('round-trips with parseTaskQuery', () => {
    const query = { page: 2, pageSize: 20, search: 'report', status: 'Completed' as const }

    expect(parseTaskQuery(toSearchParams(query))).toEqual(query)
  })
})

describe('updateTaskQuery', () => {
  const current = { page: 4, pageSize: 20, status: 'Pending' as const, search: 'report' }

  it('returns to page 1 when a filter changes', () => {
    expect(updateTaskQuery(current, { filter: 'priority', value: 'Low' })).toEqual({
      ...current,
      page: 1,
      priority: 'Low',
    })
  })

  it('removes a filter set to the empty value', () => {
    expect(updateTaskQuery(current, { filter: 'status', value: '' })).toEqual({
      page: 1,
      pageSize: 20,
      search: 'report',
    })
  })

  it('returns to page 1 when the search changes and drops a blank search', () => {
    expect(updateTaskQuery(current, { search: '   ' })).toEqual({
      page: 1,
      pageSize: 20,
      status: 'Pending',
    })
  })

  it('keeps the filters when the page changes', () => {
    expect(updateTaskQuery(current, { page: 5 })).toEqual({ ...current, page: 5 })
  })

  it('clears every filter', () => {
    expect(updateTaskQuery(current, { clear: true })).toEqual({ page: 1, pageSize: 20 })
  })
})

describe('hasActiveFilters', () => {
  it('ignores the page', () => {
    expect(hasActiveFilters({ page: 3, pageSize: 20 })).toBe(false)
    expect(hasActiveFilters({ page: 1, pageSize: 20, priority: 'Low' })).toBe(true)
  })
})
