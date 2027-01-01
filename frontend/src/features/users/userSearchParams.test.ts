import { MAX_PAGE } from '../tasks/taskSearchParams'
import { parseUserQuery, SEARCH_MAX_LENGTH, toUserSearchParams } from './userSearchParams'

describe('userSearchParams', () => {
  it('reads page, role and trimmed search, ignoring values the backend would reject', () => {
    expect(parseUserQuery(new URLSearchParams('page=2&role=Admin&search=%20ada%20'))).toEqual({
      page: 2,
      pageSize: 20,
      role: 'Admin',
      search: 'ada',
    })
    expect(parseUserQuery(new URLSearchParams('page=-1&role=Owner&search=%20'))).toEqual({
      page: 1,
      pageSize: 20,
    })
  })

  it('accepts the highest page the backend accepts, 21,474,836', () => {
    expect(MAX_PAGE).toBe(21_474_836)
    expect(parseUserQuery(new URLSearchParams({ page: '21474836' })).page).toBe(21_474_836)
  })

  it.each(['21474837', '99999999999', '1.5', 'abc'])(
    'falls back to page 1 for page=%s, which the backend would reject',
    (page) => {
      expect(parseUserQuery(new URLSearchParams({ page })).page).toBe(1)
    },
  )

  it('caps the search at the backend limit', () => {
    const query = parseUserQuery(new URLSearchParams({ search: 'a'.repeat(SEARCH_MAX_LENGTH + 5) }))

    expect(query.search).toHaveLength(SEARCH_MAX_LENGTH)
  })

  it('writes only the values that differ from the defaults', () => {
    expect(toUserSearchParams({ page: 1, pageSize: 20 }).toString()).toBe('')
    expect(
      toUserSearchParams({ page: 3, pageSize: 20, role: 'User', search: 'sam' }).toString(),
    ).toBe('search=sam&role=User&page=3')
  })
})
