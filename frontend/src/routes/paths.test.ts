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

  it.each([
    ['a tab', '/\t/evil.example'],
    ['a line feed', '/\n/evil.example'],
    ['a carriage return', '/\r/evil.example'],
    ['a tab after the path', '/tasks\t'],
  ])('falls back for a path with %s, which browsers drop from URLs', (_, from) => {
    expect(returnPath({ from }, '/tasks')).toBe('/tasks')
  })

  it('falls back when there is no state', () => {
    expect(returnPath(null, '/tasks')).toBe('/tasks')
    expect(returnPath({ from: 42 }, '/tasks')).toBe('/tasks')
  })
})
