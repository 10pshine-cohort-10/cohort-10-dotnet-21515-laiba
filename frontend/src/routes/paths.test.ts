import { returnPath } from './paths'

describe('returnPath', () => {
  it('returns a same-app path', () => {
    expect(returnPath({ from: '/tasks?status=Pending' }, '/tasks')).toBe('/tasks?status=Pending')
  })

  it.each(['https://evil.example', '//evil.example', '/\\evil.example', 'tasks'])(
    'falls back for %s, which could leave the app',
    (from) => {
      expect(returnPath({ from }, '/tasks')).toBe('/tasks')
    },
  )

  it('falls back when there is no state', () => {
    expect(returnPath(null, '/tasks')).toBe('/tasks')
    expect(returnPath({ from: 42 }, '/tasks')).toBe('/tasks')
  })
})
