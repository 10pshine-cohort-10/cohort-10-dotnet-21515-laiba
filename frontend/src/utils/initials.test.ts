import { initials } from './initials'

describe('initials', () => {
  it.each([
    ['Uma User', 'UU'],
    ['ada lovelace byron', 'AB'],
    ['Uma', 'UM'],
    ['  Sam   Second  ', 'SS'],
  ])('takes the initials of %s', (name, expected) => {
    expect(initials(name)).toBe(expected)
  })

  it.each([
    ['😀 Smith', '😀S'],
    ['A😀', 'A😀'],
    ['Zoë 😀', 'Z😀'],
  ])('never splits a character such as an emoji in %s', (name, expected) => {
    expect(initials(name)).toBe(expected)
  })

  it.each(['', '   '])('falls back to "?" for an empty name (%j)', (name) => {
    expect(initials(name)).toBe('?')
  })
})
